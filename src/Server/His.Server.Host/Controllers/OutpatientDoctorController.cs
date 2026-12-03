using System.Security.Claims;
using His.Contracts.Common;
using His.Contracts.Outpatient;
using His.Server.Core.BuildingBlocks;
using His.Server.Core.Entities;
using His.Server.Core.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SqlSugar;

namespace His.Server.Host.Controllers;

[ApiController]
[Route("api/op/doctor")]
[Authorize]
public class OutpatientDoctorController(
    ISqlSugarClient db,
    SnowflakeIdGenerator idGen,
    RxReviewService rxReview,
    ISignatureService signatureService,
    SecurityAuditService auditService) : ControllerBase
{
    [HttpGet("queue")]
    public async Task<ApiResult<List<VisitDto>>> GetQueue([FromQuery] long? deptId)
    {
        var q = db.Queryable<OpVisitEntity, CampusEntity, PatientEntity, DepartmentEntity, StaffEntity>(
            (v, c, p, d, doc) => new JoinQueryInfos(
                JoinType.Inner, v.CampusId == c.Id,
                JoinType.Inner, v.PatientId == p.Id,
                JoinType.Inner, v.DeptId == d.Id,
                JoinType.Inner, v.DoctorId == doc.Id))
            .Where((v, c, p, d, doc) => v.VisitStatus != 3);

        if (deptId.HasValue) q = q.Where((v, c, p, d, doc) => v.DeptId == deptId.Value);

        var raw = await q.OrderBy((v, c, p, d, doc) => v.VisitStatus).OrderBy((v, c, p, d, doc) => v.QueueNo)
            .Take(50)
            .Select((v, c, p, d, doc) => new
            {
                v.Id, v.VisitNo, v.CampusId, c.CampusName, v.PatientId, PatientName = p.Name, p.AllergySummary,
                v.DeptId, d.DeptName, v.DoctorId, DoctorName = doc.RealName, v.QueueNo, v.VisitStatus, v.RegTime, v.ChiefComplaint, v.MainDiagName
            }).ToListAsync();

        return ApiResult<List<VisitDto>>.Ok(raw.Select(x => new VisitDto(
            x.Id, x.VisitNo, x.CampusId, x.CampusName, x.PatientId, x.PatientName, x.AllergySummary,
            x.DeptId, x.DeptName, x.DoctorId, x.DoctorName, x.QueueNo, x.VisitStatus, x.RegTime, x.ChiefComplaint, x.MainDiagName)).ToList());
    }

    [HttpPost("visits/{visitId:long}/call")]
    public async Task<ApiResult<string>> CallPatient(long visitId)
    {
        var visit = await db.Queryable<OpVisitEntity>().FirstAsync(v => v.Id == visitId);
        if (visit is null) return ApiResult<string>.Fail("就诊记录不存在", "404");
        if (visit.VisitStatus == 0)
        {
            visit.VisitStatus = 1;
            await db.Updateable(visit).UpdateColumns(v => new { v.VisitStatus }).ExecuteCommandAsync();
        }
        return ApiResult<string>.Ok($"已叫号 {visit.QueueNo} 号进入接诊");
    }

    [HttpPost("rx-review")]
    public async Task<ApiResult<RxReviewResult>> PreReview([FromBody] SubmitConsultationRequest req)
    {
        var staffId = long.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);
        var visit = await db.Queryable<OpVisitEntity>().FirstAsync(v => v.Id == req.VisitId);
        if (visit is null) return ApiResult<RxReviewResult>.Fail("就诊记录不存在", "404");

        var review = await rxReview.ReviewPrescriptionAsync(visit.CampusId, visit.PatientId, visit.Id, staffId, req.Items);
        return ApiResult<RxReviewResult>.Ok(review);
    }

    [HttpPost("submit")]
    public async Task<ApiResult<SubmitConsultationResponse>> SubmitConsultation([FromBody] SubmitConsultationRequest req)
    {
        if (req.Items.Count == 0) return ApiResult<SubmitConsultationResponse>.Fail("请至少添加一项药品或诊疗项目", "400");

        var staffId = long.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);
        var realName = User.FindFirstValue("real_name") ?? "Doctor";
        var visit = await db.Queryable<OpVisitEntity>().FirstAsync(v => v.Id == req.VisitId);
        if (visit is null) return ApiResult<SubmitConsultationResponse>.Fail("就诊记录不存在", "404");

        // 1. 强制执行自研合理用药审查（禁止级 3 强拦截）
        var review = await rxReview.ReviewPrescriptionAsync(visit.CampusId, visit.PatientId, visit.Id, staffId, req.Items);
        if (!review.Passed)
        {
            var blockMsg = string.Join(" | ", review.Hits.Where(h => h.Level == 3).Select(h => $"{h.DrugName}: {h.Message}"));
            return ApiResult<SubmitConsultationResponse>.Fail($"合理用药禁止级拦截：{blockMsg}", "422_RX_BLOCKED");
        }
        if (review.MaxLevel == 2 && !req.ConfirmWarnings)
        {
            var warnMsg = string.Join(" | ", review.Hits.Where(h => h.Level == 2).Select(h => $"{h.RuleName}: {h.Message}"));
            return ApiResult<SubmitConsultationResponse>.Fail($"合理用药警示：{warnMsg}", "422_RX_WARN");
        }

        // 2. 构建处方明细并计算总额
        var itemIds = req.Items.Select(x => x.ChargeItemId).Distinct().ToList();
        var chargeItems = await db.Queryable<ChargeItemEntity>().Where(x => itemIds.Contains(x.Id)).ToListAsync();
        var ciMap = chargeItems.ToDictionary(x => x.Id);
        var drugs = await db.Queryable<DrugEntity>().Where(d => itemIds.Contains(d.ChargeItemId)).ToListAsync();
        var drugByCi = drugs.ToDictionary(d => d.ChargeItemId);

        var prescId = idGen.NextId();
        var prescNo = $"RX{DateTime.Now:yyyyMMdd}{prescId % 100000:D5}";
        var details = new List<OpPrescriptionDetailEntity>();
        decimal total = 0;

        foreach (var line in req.Items)
        {
            if (!ciMap.TryGetValue(line.ChargeItemId, out var ci)) continue;
            var amt = Math.Round(ci.UnitPrice * line.Quantity, 2);
            total += amt;
            drugByCi.TryGetValue(ci.Id, out var drug);
            details.Add(new OpPrescriptionDetailEntity
            {
                Id = idGen.NextId(),
                PrescId = prescId,
                ChargeItemId = ci.Id,
                DrugId = drug?.Id,
                ItemName = ci.ItemName,
                Spec = ci.Spec,
                Dosage = line.Dosage ?? "常规剂量",
                UsageFreq = line.UsageFreq ?? "口服 / qd",
                Quantity = line.Quantity,
                Unit = ci.Unit,
                UnitPrice = ci.UnitPrice,
                Amount = amt,
                ExecDeptId = visit.CampusId == 102 ? 2003 : 1004
            });
        }

        // 3. SM2 自动电子签名
        var signPlain = $"{prescNo}|{visit.VisitNo}|{req.MainDiagName}|{total:F2}|{string.Join(",", details.Select(d => d.ItemName + "x" + d.Quantity))}";
        var sig = await signatureService.SignAsync(staffId, realName, new His.Contracts.Foundation.PkiSignRequest("PRESC", prescId, signPlain));

        // 4. 落库诊断、处方主表、明细并更新就诊状态
        visit.VisitStatus = 2;
        visit.ChiefComplaint = req.ChiefComplaint;
        visit.MainDiagName = req.MainDiagName;
        await db.Updateable(visit).UpdateColumns(v => new { v.VisitStatus, v.ChiefComplaint, v.MainDiagName }).ExecuteCommandAsync();

        await db.Insertable(new OpDiagnosisEntity
        {
            Id = idGen.NextId(), VisitId = visit.Id,
            IcdCode = string.IsNullOrWhiteSpace(req.MainDiagCode) ? "I20.000" : req.MainDiagCode,
            DiagName = string.IsNullOrWhiteSpace(req.MainDiagName) ? "待查" : req.MainDiagName,
            IsMain = 1
        }).ExecuteCommandAsync();

        await db.Insertable(new OpPrescriptionEntity
        {
            Id = prescId, PrescNo = prescNo, CampusId = visit.CampusId, VisitId = visit.Id,
            PatientId = visit.PatientId, DeptId = visit.DeptId, DoctorId = staffId,
            RxReviewStatus = review.MaxLevel == 2 ? (short)2 : (short)1,
            Status = 1, TotalAmount = total, SignatureId = sig.SignatureId, CreatedAt = DateTimeOffset.UtcNow
        }).ExecuteCommandAsync();

        await db.Insertable(details).ExecuteCommandAsync();

        await auditService.WriteAsync(HttpContext.TraceIdentifier, visit.CampusId, staffId, visit.DeptId,
            HttpContext.Connection.RemoteIpAddress?.ToString(), "OP_PRESC_SUBMIT", "outpatient", "prescription", prescId,
            new { prescNo, total, sig.SignatureId });

        return ApiResult<SubmitConsultationResponse>.Ok(new SubmitConsultationResponse(prescId, prescNo, total, sig.SignatureId, review));
    }
}
