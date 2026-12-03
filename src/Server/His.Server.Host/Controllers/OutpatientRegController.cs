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
[Route("api/op/reg")]
[Authorize]
public class OutpatientRegController(
    ISqlSugarClient db,
    SnowflakeIdGenerator idGen,
    SecurityAuditService auditService) : ControllerBase
{
    [HttpGet("patients")]
    public async Task<ApiResult<List<PatientDto>>> SearchPatients([FromQuery] string? keyword)
    {
        var q = db.Queryable<PatientEntity>().Where(p => p.IsDeleted == 0);
        if (!string.IsNullOrWhiteSpace(keyword))
        {
            var kw = keyword.Trim().ToUpperInvariant();
            q = q.Where(p => p.Name.ToUpper().Contains(kw) || p.PatientNo.ToUpper().Contains(kw)
                          || (p.PinyinCode != null && p.PinyinCode.ToUpper().Contains(kw)));
        }
        var list = await q.OrderByDescending(p => p.Id).Take(50).ToListAsync();
        return ApiResult<List<PatientDto>>.Ok(list.Select(p =>
            new PatientDto(p.Id, p.PatientNo, p.Name, p.Gender, p.BirthDate, p.PhoneMask, p.FeeType, p.AllergySummary)).ToList());
    }

    [HttpPost("patients")]
    public async Task<ApiResult<PatientDto>> CreatePatient([FromBody] CreatePatientRequest req)
    {
        if (string.IsNullOrWhiteSpace(req.Name))
            return ApiResult<PatientDto>.Fail("患者姓名不能为空", "400");

        var pid = idGen.NextId();
        var pno = $"P{DateTime.Now:yyMMdd}{pid % 10000:D4}";
        var maskPhone = string.IsNullOrWhiteSpace(req.Phone) ? null
            : req.Phone.Length >= 7 ? $"{req.Phone[..3]}****{req.Phone[^4..]}" : req.Phone;
        var summary = string.IsNullOrWhiteSpace(req.AllergyName) ? null : req.AllergyName.Trim();

        var entity = new PatientEntity
        {
            Id = pid,
            PatientNo = pno,
            Name = req.Name.Trim(),
            Gender = req.Gender,
            BirthDate = new DateTime(1985, 1, 1),
            PhoneMask = maskPhone,
            FeeType = req.FeeType <= 0 ? (short)1 : req.FeeType,
            AllergySummary = summary
        };
        await db.Insertable(entity).ExecuteCommandAsync();

        if (!string.IsNullOrWhiteSpace(req.AllergyGroupCode) && !string.IsNullOrWhiteSpace(summary))
        {
            await db.Insertable(new PatientAllergyEntity
            {
                Id = idGen.NextId(),
                PatientId = pid,
                AllergenType = 1,
                AllergenCode = req.AllergyGroupCode.Trim().ToUpperInvariant(),
                AllergenName = summary,
                Severity = 3,
                IsActive = 1
            }).ExecuteCommandAsync();
        }

        return ApiResult<PatientDto>.Ok(new PatientDto(
            entity.Id, entity.PatientNo, entity.Name, entity.Gender, entity.BirthDate, entity.PhoneMask, entity.FeeType, entity.AllergySummary));
    }

    [HttpGet("schedules")]
    public async Task<ApiResult<List<ScheduleDto>>> GetTodaySchedules([FromQuery] long? campusId)
    {
        // 自动确保今日存在演示排班（跨天后自动补齐）
        var today = DateTime.Today;
        var hasToday = await db.Queryable<OpScheduleEntity>().AnyAsync(s => s.ScheduleDate == today);
        if (!hasToday)
        {
            await db.Insertable(new List<OpScheduleEntity>
            {
                new() { Id = idGen.NextId(), CampusId = 101, ScheduleDate = today, TimeSlot = 1, DeptId = 1002, DoctorId = 4002, RegType = 2, ChargeItemId = 5002, TotalQuota = 30, UsedQuota = 0 },
                new() { Id = idGen.NextId(), CampusId = 102, ScheduleDate = today, TimeSlot = 1, DeptId = 2001, DoctorId = 4002, RegType = 2, ChargeItemId = 5002, TotalQuota = 30, UsedQuota = 0 }
            }).ExecuteCommandAsync();
        }

        var q = db.Queryable<OpScheduleEntity, CampusEntity, DepartmentEntity, StaffEntity, ChargeItemEntity>(
            (s, c, d, doc, ci) => new JoinQueryInfos(
                JoinType.Inner, s.CampusId == c.Id,
                JoinType.Inner, s.DeptId == d.Id,
                JoinType.Inner, s.DoctorId == doc.Id,
                JoinType.Inner, s.ChargeItemId == ci.Id))
            .Where((s, c, d, doc, ci) => s.ScheduleDate == today && s.Status == 1);

        if (campusId.HasValue) q = q.Where((s, c, d, doc, ci) => s.CampusId == campusId.Value);

        var raw = await q.Select((s, c, d, doc, ci) => new
        {
            s.Id, s.CampusId, c.CampusName, s.DeptId, d.DeptName,
            s.DoctorId, DoctorName = doc.RealName, s.TimeSlot, s.RegType,
            RegFee = ci.UnitPrice, s.TotalQuota, s.UsedQuota
        }).ToListAsync();

        return ApiResult<List<ScheduleDto>>.Ok(raw.Select(x => new ScheduleDto(
            x.Id, x.CampusId, x.CampusName, x.DeptId, x.DeptName,
            x.DoctorId, x.DoctorName, x.TimeSlot, x.RegType, x.RegFee, x.TotalQuota, x.UsedQuota)).ToList());
    }

    [HttpPost("register")]
    public async Task<ApiResult<VisitDto>> Register([FromBody] RegisterVisitRequest req)
    {
        var staffId = long.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);
        var pat = await db.Queryable<PatientEntity>().FirstAsync(p => p.Id == req.PatientId);
        var sch = await db.Queryable<OpScheduleEntity>().FirstAsync(s => s.Id == req.ScheduleId);
        if (pat is null || sch is null) return ApiResult<VisitDto>.Fail("患者或排班不存在", "404");

        // 乐观锁原子扣减号源，防并发超号
        var affected = await db.Ado.ExecuteCommandAsync(
            "UPDATE outpatient.schedule SET used_quota = used_quota + 1, row_version = row_version + 1 WHERE id = @id AND used_quota < total_quota AND row_version = @ver",
            new { id = sch.Id, ver = sch.RowVersion });
        if (affected == 0) return ApiResult<VisitDto>.Fail("号源已满或并发冲突，请刷新重试", "409");

        var vid = idGen.NextId();
        var vno = $"OP{DateTime.Now:yyyyMMdd}{vid % 100000:D5}";
        var queueNo = sch.UsedQuota + 1;
        var visit = new OpVisitEntity
        {
            Id = vid,
            VisitNo = vno,
            CampusId = sch.CampusId,
            PatientId = pat.Id,
            ScheduleId = sch.Id,
            DeptId = sch.DeptId,
            DoctorId = sch.DoctorId,
            QueueNo = queueNo,
            FeeType = pat.FeeType,
            VisitStatus = 0,
            RegTime = DateTimeOffset.UtcNow
        };
        await db.Insertable(visit).ExecuteCommandAsync();

        var campus = await db.Queryable<CampusEntity>().FirstAsync(c => c.Id == sch.CampusId);
        var dept = await db.Queryable<DepartmentEntity>().FirstAsync(d => d.Id == sch.DeptId);
        var doc = await db.Queryable<StaffEntity>().FirstAsync(d => d.Id == sch.DoctorId);

        await auditService.WriteAsync(HttpContext.TraceIdentifier, sch.CampusId, staffId, sch.DeptId,
            HttpContext.Connection.RemoteIpAddress?.ToString(), "OP_REGISTER", "outpatient", "visit", vid,
            new { vno, pat.Name, dept.DeptName, queueNo });

        return ApiResult<VisitDto>.Ok(new VisitDto(
            vid, vno, sch.CampusId, campus.CampusName, pat.Id, pat.Name, pat.AllergySummary,
            sch.DeptId, dept.DeptName, sch.DoctorId, doc.RealName, queueNo, 0, visit.RegTime, null, null));
    }

    [HttpGet("visits")]
    public async Task<ApiResult<List<VisitDto>>> GetTodayVisits([FromQuery] long? campusId)
    {
        var q = db.Queryable<OpVisitEntity, CampusEntity, PatientEntity, DepartmentEntity, StaffEntity>(
            (v, c, p, d, doc) => new JoinQueryInfos(
                JoinType.Inner, v.CampusId == c.Id,
                JoinType.Inner, v.PatientId == p.Id,
                JoinType.Inner, v.DeptId == d.Id,
                JoinType.Inner, v.DoctorId == doc.Id));
        if (campusId.HasValue) q = q.Where((v, c, p, d, doc) => v.CampusId == campusId.Value);

        var raw = await q.OrderByDescending((v, c, p, d, doc) => v.RegTime).Take(50)
            .Select((v, c, p, d, doc) => new
            {
                v.Id, v.VisitNo, v.CampusId, c.CampusName, v.PatientId, PatientName = p.Name, p.AllergySummary,
                v.DeptId, d.DeptName, v.DoctorId, DoctorName = doc.RealName, v.QueueNo, v.VisitStatus, v.RegTime, v.ChiefComplaint, v.MainDiagName
            }).ToListAsync();

        return ApiResult<List<VisitDto>>.Ok(raw.Select(x => new VisitDto(
            x.Id, x.VisitNo, x.CampusId, x.CampusName, x.PatientId, x.PatientName, x.AllergySummary,
            x.DeptId, x.DeptName, x.DoctorId, x.DoctorName, x.QueueNo, x.VisitStatus, x.RegTime, x.ChiefComplaint, x.MainDiagName)).ToList());
    }

    [HttpPost("visits/{id:long}/cancel")]
    public async Task<ApiResult<string>> CancelVisit(long id)
    {
        var visit = await db.Queryable<OpVisitEntity>().FirstAsync(v => v.Id == id);
        if (visit is null) return ApiResult<string>.Fail("挂号记录不存在", "404");
        if (visit.VisitStatus != 0) return ApiResult<string>.Fail("仅待诊状态允许退号", "400");

        visit.VisitStatus = 3;
        await db.Updateable(visit).UpdateColumns(v => new { v.VisitStatus }).ExecuteCommandAsync();
        await db.Ado.ExecuteCommandAsync("UPDATE outpatient.schedule SET used_quota = GREATEST(0, used_quota - 1) WHERE id = @sid", new { sid = visit.ScheduleId });
        return ApiResult<string>.Ok("退号成功，号源已释放");
    }
}
