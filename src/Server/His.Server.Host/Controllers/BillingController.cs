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
[Route("api/billing")]
[Authorize]
public class BillingController(
    ISqlSugarClient db,
    SnowflakeIdGenerator idGen,
    SecurityAuditService auditService) : ControllerBase
{
    [HttpGet("pending-prescriptions")]
    public async Task<ApiResult<List<PrescriptionDto>>> GetPendingPrescriptions()
    {
        var raw = await db.Queryable<OpPrescriptionEntity, PatientEntity, DepartmentEntity, StaffEntity>(
            (p, pat, d, doc) => new JoinQueryInfos(
                JoinType.Inner, p.PatientId == pat.Id,
                JoinType.Inner, p.DeptId == d.Id,
                JoinType.Inner, p.DoctorId == doc.Id))
            .Where((p, pat, d, doc) => p.Status == 1)
            .OrderByDescending((p, pat, d, doc) => p.CreatedAt)
            .Take(50)
            .Select((p, pat, d, doc) => new
            {
                p.Id, p.PrescNo, p.CampusId, p.VisitId, p.PatientId,
                PatientName = pat.Name, d.DeptName, DoctorName = doc.RealName,
                p.Status, p.TotalAmount, p.SignatureId, p.CreatedAt
            }).ToListAsync();

        var ids = raw.Select(x => x.Id).ToList();
        var dtls = ids.Count > 0 ? await db.Queryable<OpPrescriptionDetailEntity>().Where(d => ids.Contains(d.PrescId)).ToListAsync() : [];
        var dtlMap = dtls.GroupBy(d => d.PrescId).ToDictionary(g => g.Key, g => g.Select(d =>
            new PrescriptionDetailDto(d.Id, d.ChargeItemId, d.DrugId, d.ItemName, d.Spec, d.Quantity, d.Unit, d.UnitPrice, d.Amount)).ToList());

        return ApiResult<List<PrescriptionDto>>.Ok(raw.Select(x => new PrescriptionDto(
            x.Id, x.PrescNo, x.CampusId, x.VisitId, x.PatientId, x.PatientName, x.DeptName, x.DoctorName,
            x.Status, x.TotalAmount, x.SignatureId, x.CreatedAt, dtlMap.GetValueOrDefault(x.Id, []))).ToList());
    }

    [HttpPost("pay")]
    public async Task<ApiResult<SettlementDto>> PayPrescription([FromBody] PayPrescriptionRequest req)
    {
        var cashierId = long.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);
        var presc = await db.Queryable<OpPrescriptionEntity>().FirstAsync(p => p.Id == req.PrescriptionId);
        if (presc is null) return ApiResult<SettlementDto>.Fail("处方不存在", "404");
        if (presc.Status != 1) return ApiResult<SettlementDto>.Fail("该处方已收费或状态不可收费", "400");

        var pat = await db.Queryable<PatientEntity>().FirstAsync(p => p.Id == presc.PatientId);
        var dtls = await db.Queryable<OpPrescriptionDetailEntity>().Where(d => d.PrescId == presc.Id).ToListAsync();

        var settleId = idGen.NextId();
        var settleNo = $"ST{DateTime.Now:yyyyMMdd}{settleId % 100000:D5}";
        var now = DateTimeOffset.UtcNow;

        var settle = new SettlementEntity
        {
            Id = settleId, SettleNo = settleNo, CampusId = presc.CampusId, PatientId = presc.PatientId,
            PatientName = pat?.Name ?? "", VisitType = 1, VisitId = presc.VisitId, PrescId = presc.Id,
            TotalAmount = presc.TotalAmount, SelfPayAmount = presc.TotalAmount,
            PayChannel = req.PayChannel, IsRefund = 0, CashierId = cashierId, SettleTime = now
        };
        await db.Insertable(settle).ExecuteCommandAsync();

        var chargeDetails = dtls.Select(d => new ChargeDetailEntity
        {
            Id = idGen.NextId(), CampusId = presc.CampusId, PatientId = presc.PatientId, VisitType = 1,
            VisitId = presc.VisitId, SourceType = 2, SourceId = d.Id, ChargeItemId = d.ChargeItemId,
            ItemName = d.ItemName, FeeClassCode = "XYF", UnitPrice = d.UnitPrice, Quantity = d.Quantity,
            TotalAmount = d.Amount, OrderDeptId = presc.DeptId, ExecDeptId = d.ExecDeptId ?? 1004,
            SettlementId = settleId, ChargeTime = now, OperatorId = cashierId
        }).ToList();
        await db.Insertable(chargeDetails).ExecuteCommandAsync();

        presc.Status = 2; // 已收费待发药
        await db.Updateable(presc).UpdateColumns(p => new { p.Status }).ExecuteCommandAsync();

        await auditService.WriteAsync(HttpContext.TraceIdentifier, presc.CampusId, cashierId, presc.DeptId,
            HttpContext.Connection.RemoteIpAddress?.ToString(), "BILL_PAY", "billing", "settlement", settleId,
            new { settleNo, presc.PrescNo, presc.TotalAmount });

        return ApiResult<SettlementDto>.Ok(new SettlementDto(
            settleId, settleNo, presc.CampusId, settle.PatientName, presc.Id, settle.TotalAmount,
            settle.PayChannel, 0, null, now));
    }

    [HttpGet("settlements")]
    public async Task<ApiResult<List<SettlementDto>>> GetSettlements()
    {
        var list = await db.Queryable<SettlementEntity>().OrderByDescending(s => s.SettleTime).Take(50).ToListAsync();
        return ApiResult<List<SettlementDto>>.Ok(list.Select(s => new SettlementDto(
            s.Id, s.SettleNo, s.CampusId, s.PatientName, s.PrescId, s.TotalAmount,
            s.PayChannel, s.IsRefund, s.DailyCloseId, s.SettleTime)).ToList());
    }

    [HttpPost("settlements/{id:long}/refund")]
    public async Task<ApiResult<SettlementDto>> Refund(long id)
    {
        var cashierId = long.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);
        var origin = await db.Queryable<SettlementEntity>().FirstAsync(s => s.Id == id);
        if (origin is null || origin.IsRefund == 1) return ApiResult<SettlementDto>.Fail("无效结算单或已为红冲单", "400");

        var alreadyRefunded = await db.Queryable<SettlementEntity>().AnyAsync(s => s.RefundOriginId == origin.Id);
        if (alreadyRefunded) return ApiResult<SettlementDto>.Fail("该结算单已红冲，禁止重复退费", "409");

        if (origin.PrescId.HasValue)
        {
            var presc = await db.Queryable<OpPrescriptionEntity>().FirstAsync(p => p.Id == origin.PrescId.Value);
            if (presc is not null && presc.Status == 3)
                return ApiResult<SettlementDto>.Fail("该处方已发药，请先到门诊药房完成退药入库后再退费红冲！", "400_NEED_RETURN_DRUG");
            if (presc is not null)
            {
                presc.Status = 5; // 已退费红冲
                await db.Updateable(presc).UpdateColumns(p => new { p.Status }).ExecuteCommandAsync();
            }
        }

        var refundId = idGen.NextId();
        var refundNo = $"RF{DateTime.Now:yyyyMMdd}{refundId % 100000:D5}";
        var now = DateTimeOffset.UtcNow;
        var refund = new SettlementEntity
        {
            Id = refundId, SettleNo = refundNo, CampusId = origin.CampusId, PatientId = origin.PatientId,
            PatientName = origin.PatientName, VisitType = origin.VisitType, VisitId = origin.VisitId, PrescId = origin.PrescId,
            TotalAmount = -origin.TotalAmount, SelfPayAmount = -origin.SelfPayAmount,
            PayChannel = origin.PayChannel, IsRefund = 1, RefundOriginId = origin.Id, CashierId = cashierId, SettleTime = now
        };
        await db.Insertable(refund).ExecuteCommandAsync();

        // 费用明细负流水红冲
        var originDtls = await db.Queryable<ChargeDetailEntity>().Where(c => c.SettlementId == origin.Id).ToListAsync();
        var negDtls = originDtls.Select(d => new ChargeDetailEntity
        {
            Id = idGen.NextId(), CampusId = d.CampusId, PatientId = d.PatientId, VisitType = d.VisitType,
            VisitId = d.VisitId, SourceType = d.SourceType, SourceId = d.SourceId, ChargeItemId = d.ChargeItemId,
            ItemName = d.ItemName, FeeClassCode = d.FeeClassCode, UnitPrice = d.UnitPrice,
            Quantity = -d.Quantity, TotalAmount = -d.TotalAmount, OrderDeptId = d.OrderDeptId, ExecDeptId = d.ExecDeptId,
            RefundOriginId = d.Id, SettlementId = refundId, ChargeTime = now, OperatorId = cashierId
        }).ToList();
        if (negDtls.Count > 0) await db.Insertable(negDtls).ExecuteCommandAsync();

        await auditService.WriteAsync(HttpContext.TraceIdentifier, origin.CampusId, cashierId, null,
            HttpContext.Connection.RemoteIpAddress?.ToString(), "BILL_REFUND", "billing", "settlement", refundId,
            new { refundNo, origin.SettleNo, refund.TotalAmount });

        return ApiResult<SettlementDto>.Ok(new SettlementDto(
            refundId, refundNo, refund.CampusId, refund.PatientName, refund.PrescId, refund.TotalAmount,
            refund.PayChannel, 1, null, now));
    }

    [HttpPost("daily-close")]
    public async Task<ApiResult<DailyCloseDto>> DailyClose()
    {
        var cashierId = long.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);
        var unclosed = await db.Queryable<SettlementEntity>().Where(s => s.DailyCloseId == null).ToListAsync();
        if (unclosed.Count == 0) return ApiResult<DailyCloseDto>.Fail("当前无未日结的收费/退费单据", "400");

        var closeId = idGen.NextId();
        var closeNo = $"DC{DateTime.Now:yyyyMMdd}{closeId % 10000:D4}";
        var income = unclosed.Where(x => x.IsRefund == 0).Sum(x => x.TotalAmount);
        var refund = unclosed.Where(x => x.IsRefund == 1).Sum(x => Math.Abs(x.TotalAmount));
        var net = income - refund;
        var now = DateTimeOffset.UtcNow;

        await db.Insertable(new DailyCloseEntity
        {
            Id = closeId, CloseNo = closeNo, CampusId = unclosed[0].CampusId, CashierId = cashierId,
            TotalIncome = income, TotalRefund = refund, NetAmount = net, SettleCount = unclosed.Count, CreatedAt = now
        }).ExecuteCommandAsync();

        var ids = unclosed.Select(x => x.Id).ToList();
        await db.Updateable<SettlementEntity>().SetColumns(s => s.DailyCloseId == closeId).Where(s => ids.Contains(s.Id)).ExecuteCommandAsync();

        return ApiResult<DailyCloseDto>.Ok(new DailyCloseDto(closeId, closeNo, income, refund, net, unclosed.Count, now));
    }
}
