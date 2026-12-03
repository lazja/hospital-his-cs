using System.Security.Claims;
using His.Contracts.Common;
using His.Contracts.Foundation;
using His.Server.Core.Entities;
using His.Server.Core.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SqlSugar;

namespace His.Server.Host.Controllers;

[ApiController]
[Route("api/foundation")]
[Authorize]
public class FoundationController(
    ISqlSugarClient db,
    ISignatureService signatureService,
    SecurityAuditService auditService) : ControllerBase
{
    // ---------- 危急值闭环 ----------
    [HttpGet("critical-alerts")]
    public async Task<ApiResult<List<CriticalAlertDto>>> GetCriticalAlerts([FromQuery] short? status)
    {
        var q = db.Queryable<CriticalValueAlertEntity>();
        if (status.HasValue) q = q.Where(x => x.Status == status.Value);
        var list = await q.OrderByDescending(x => x.ReportedAt).Take(50).ToListAsync();

        return ApiResult<List<CriticalAlertDto>>.Ok(list.Select(x => new CriticalAlertDto(
            x.Id, x.CampusId, x.SourceType, x.PatientId, x.PatientName,
            x.WardName, x.BedNo, x.ItemName, x.ResultValue, x.AlertDesc,
            x.ReportedAt, x.Status, x.HandleNote, x.DoctorHandleAt)).ToList());
    }

    [HttpPost("critical-alerts/{id:long}/handle")]
    public async Task<ApiResult<string>> HandleCriticalAlert(long id, [FromBody] HandleCriticalAlertRequest req)
    {
        if (string.IsNullOrWhiteSpace(req.HandleNote))
            return ApiResult<string>.Fail("必须填写临床处置意见", "400");

        var staffId = long.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);
        var alert = await db.Queryable<CriticalValueAlertEntity>().FirstAsync(x => x.Id == id);
        if (alert is null) return ApiResult<string>.Fail("危急值记录不存在", "404");

        alert.Status = 2;
        alert.DoctorHandleBy = staffId;
        alert.DoctorHandleAt = DateTimeOffset.UtcNow;
        alert.HandleNote = req.HandleNote.Trim();
        await db.Updateable(alert).ExecuteCommandAsync();

        await auditService.WriteAsync(
            HttpContext.TraceIdentifier, alert.CampusId, staffId, alert.DeptId,
            HttpContext.Connection.RemoteIpAddress?.ToString(),
            "CRITICAL_ALERT_HANDLED", "orders", "critical_value_alert", alert.Id,
            new { alert.PatientName, alert.ItemName, alert.HandleNote });

        return ApiResult<string>.Ok("危急值已处置闭环并写入安全审计");
    }

    // ---------- 自建 SM2-PKI 电子签名 ----------
    [HttpPost("pki/sign")]
    public async Task<ApiResult<PkiSignResponse>> Sign([FromBody] PkiSignRequest req)
    {
        var staffId = long.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);
        var realName = User.FindFirstValue("real_name") ?? "Unknown";
        var res = await signatureService.SignAsync(staffId, realName, req);

        await auditService.WriteAsync(
            HttpContext.TraceIdentifier, null, staffId, null,
            HttpContext.Connection.RemoteIpAddress?.ToString(),
            "PKI_SM2_SIGN", "pki", "signature", res.SignatureId,
            new { req.BizType, req.BizId, res.CertSerialNo });

        return ApiResult<PkiSignResponse>.Ok(res);
    }

    [HttpPost("pki/verify/{signatureId:long}")]
    public async Task<ApiResult<PkiVerifyResponse>> Verify(long signatureId, [FromBody] string plainContent)
    {
        var res = await signatureService.VerifyAsync(signatureId, plainContent);
        return ApiResult<PkiVerifyResponse>.Ok(res);
    }

    // ---------- 等保三级审计日志与哈希链验真 ----------
    [HttpGet("audit/logs")]
    public async Task<ApiResult<List<SecurityAuditLogDto>>> GetAuditLogs()
    {
        var list = await db.Queryable<SecurityAuditLogEntity>()
            .OrderByDescending(x => x.Id)
            .Take(50)
            .ToListAsync();

        return ApiResult<List<SecurityAuditLogDto>>.Ok(list.Select(x => new SecurityAuditLogDto(
            x.Id, x.TraceId, x.CampusId, x.StaffId, x.ActionType,
            x.TargetTable, x.TargetId, x.PrevHash, x.RecordHash, x.CreatedAt)).ToList());
    }

    [HttpGet("audit/verify-chain")]
    public async Task<ApiResult<AuditChainVerifyResponse>> VerifyAuditChain()
    {
        var res = await auditService.VerifyChainAsync(500);
        return ApiResult<AuditChainVerifyResponse>.Ok(res);
    }
}
