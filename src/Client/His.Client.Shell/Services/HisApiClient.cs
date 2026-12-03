using System.Net.Http.Headers;
using System.Net.Http.Json;
using His.Contracts.Auth;
using His.Contracts.Common;
using His.Contracts.Foundation;
using His.Contracts.MasterData;
using His.Contracts.Outpatient;

namespace His.Client.Shell.Services;

public class HisApiClient
{
    private readonly HttpClient _http;

    public HisApiClient(string baseUrl = "http://127.0.0.1:5080")
    {
        _http = new HttpClient { BaseAddress = new Uri(baseUrl.TrimEnd('/') + "/"), Timeout = TimeSpan.FromSeconds(15) };
    }

    public void SetToken(string? token)
    {
        _http.DefaultRequestHeaders.Authorization = string.IsNullOrWhiteSpace(token)
            ? null
            : new AuthenticationHeaderValue("Bearer", token);
    }

    // ---------- P0 底座 ----------
    public async Task<ApiResult<LoginResponse>> LoginAsync(string username, string password)
    {
        var resp = await _http.PostAsJsonAsync("api/auth/login", new LoginRequest(username, password));
        return await resp.Content.ReadFromJsonAsync<ApiResult<LoginResponse>>() ?? ApiResult<LoginResponse>.Fail("响应解析失败");
    }

    public async Task<ApiResult<List<string>>> GetEffectivePermissionsAsync(long deptId)
        => await _http.GetFromJsonAsync<ApiResult<List<string>>>($"api/auth/effective-permissions?deptId={deptId}")
           ?? ApiResult<List<string>>.Fail("获取权限失败");

    public async Task<ApiResult<List<ChargeItemDto>>> SearchChargeItemsAsync(string? keyword)
        => await _http.GetFromJsonAsync<ApiResult<List<ChargeItemDto>>>($"api/masterdata/charge-items?keyword={Uri.EscapeDataString(keyword ?? "")}")
           ?? ApiResult<List<ChargeItemDto>>.Fail("查询字典失败");

    public async Task<ApiResult<List<CriticalAlertDto>>> GetCriticalAlertsAsync(short? status = null)
        => await _http.GetFromJsonAsync<ApiResult<List<CriticalAlertDto>>>($"api/foundation/critical-alerts{(status.HasValue ? $"?status={status.Value}" : "")}")
           ?? ApiResult<List<CriticalAlertDto>>.Fail("获取危急值失败");

    public async Task<ApiResult<string>> HandleCriticalAlertAsync(long id, string note)
    {
        var resp = await _http.PostAsJsonAsync($"api/foundation/critical-alerts/{id}/handle", new HandleCriticalAlertRequest(note));
        return await resp.Content.ReadFromJsonAsync<ApiResult<string>>() ?? ApiResult<string>.Fail("处置失败");
    }

    public async Task<ApiResult<PkiSignResponse>> SignAsync(string bizType, long bizId, string plainContent)
    {
        var resp = await _http.PostAsJsonAsync("api/foundation/pki/sign", new PkiSignRequest(bizType, bizId, plainContent));
        return await resp.Content.ReadFromJsonAsync<ApiResult<PkiSignResponse>>() ?? ApiResult<PkiSignResponse>.Fail("签名失败");
    }

    public async Task<ApiResult<PkiVerifyResponse>> VerifyAsync(long sigId, string plainContent)
    {
        var resp = await _http.PostAsJsonAsync($"api/foundation/pki/verify/{sigId}", plainContent);
        return await resp.Content.ReadFromJsonAsync<ApiResult<PkiVerifyResponse>>() ?? ApiResult<PkiVerifyResponse>.Fail("验签失败");
    }

    public async Task<ApiResult<List<SecurityAuditLogDto>>> GetAuditLogsAsync()
        => await _http.GetFromJsonAsync<ApiResult<List<SecurityAuditLogDto>>>("api/foundation/audit/logs")
           ?? ApiResult<List<SecurityAuditLogDto>>.Fail("获取审计日志失败");

    public async Task<ApiResult<AuditChainVerifyResponse>> VerifyAuditChainAsync()
        => await _http.GetFromJsonAsync<ApiResult<AuditChainVerifyResponse>>("api/foundation/audit/verify-chain")
           ?? ApiResult<AuditChainVerifyResponse>.Fail("校验哈希链失败");

    // ---------- P1 门诊挂号与 EMPI ----------
    public async Task<ApiResult<List<PatientDto>>> SearchPatientsAsync(string? keyword)
        => await _http.GetFromJsonAsync<ApiResult<List<PatientDto>>>($"api/op/reg/patients?keyword={Uri.EscapeDataString(keyword ?? "")}")
           ?? ApiResult<List<PatientDto>>.Fail("查询患者失败");

    public async Task<ApiResult<PatientDto>> CreatePatientAsync(CreatePatientRequest req)
    {
        var resp = await _http.PostAsJsonAsync("api/op/reg/patients", req);
        return await resp.Content.ReadFromJsonAsync<ApiResult<PatientDto>>() ?? ApiResult<PatientDto>.Fail("建档失败");
    }

    public async Task<ApiResult<List<ScheduleDto>>> GetTodaySchedulesAsync(long? campusId = null)
        => await _http.GetFromJsonAsync<ApiResult<List<ScheduleDto>>>($"api/op/reg/schedules{(campusId.HasValue ? $"?campusId={campusId.Value}" : "")}")
           ?? ApiResult<List<ScheduleDto>>.Fail("获取排班失败");

    public async Task<ApiResult<VisitDto>> RegisterVisitAsync(long patientId, long scheduleId)
    {
        var resp = await _http.PostAsJsonAsync("api/op/reg/register", new RegisterVisitRequest(patientId, scheduleId));
        return await resp.Content.ReadFromJsonAsync<ApiResult<VisitDto>>() ?? ApiResult<VisitDto>.Fail("挂号失败");
    }

    public async Task<ApiResult<List<VisitDto>>> GetTodayVisitsAsync()
        => await _http.GetFromJsonAsync<ApiResult<List<VisitDto>>>("api/op/reg/visits")
           ?? ApiResult<List<VisitDto>>.Fail("获取挂号记录失败");

    public async Task<ApiResult<string>> CancelVisitAsync(long visitId)
    {
        var resp = await _http.PostAsync($"api/op/reg/visits/{visitId}/cancel", null);
        return await resp.Content.ReadFromJsonAsync<ApiResult<string>>() ?? ApiResult<string>.Fail("退号失败");
    }

    // ---------- P1 门诊医生站与合理用药 ----------
    public async Task<ApiResult<List<VisitDto>>> GetDoctorQueueAsync(long? deptId = null)
        => await _http.GetFromJsonAsync<ApiResult<List<VisitDto>>>($"api/op/doctor/queue{(deptId.HasValue ? $"?deptId={deptId.Value}" : "")}")
           ?? ApiResult<List<VisitDto>>.Fail("获取候诊队列失败");

    public async Task<ApiResult<string>> CallPatientAsync(long visitId)
    {
        var resp = await _http.PostAsync($"api/op/doctor/visits/{visitId}/call", null);
        return await resp.Content.ReadFromJsonAsync<ApiResult<string>>() ?? ApiResult<string>.Fail("叫号失败");
    }

    public async Task<ApiResult<SubmitConsultationResponse>> SubmitConsultationAsync(SubmitConsultationRequest req)
    {
        var resp = await _http.PostAsJsonAsync("api/op/doctor/submit", req);
        return await resp.Content.ReadFromJsonAsync<ApiResult<SubmitConsultationResponse>>() ?? ApiResult<SubmitConsultationResponse>.Fail("提交失败");
    }

    // ---------- P1 门诊收费、红冲、日结 ----------
    public async Task<ApiResult<List<PrescriptionDto>>> GetPendingPayPrescriptionsAsync()
        => await _http.GetFromJsonAsync<ApiResult<List<PrescriptionDto>>>("api/billing/pending-prescriptions")
           ?? ApiResult<List<PrescriptionDto>>.Fail("获取待收费失败");

    public async Task<ApiResult<SettlementDto>> PayPrescriptionAsync(long prescId, short payChannel = 2)
    {
        var resp = await _http.PostAsJsonAsync("api/billing/pay", new PayPrescriptionRequest(prescId, payChannel));
        return await resp.Content.ReadFromJsonAsync<ApiResult<SettlementDto>>() ?? ApiResult<SettlementDto>.Fail("收费失败");
    }

    public async Task<ApiResult<List<SettlementDto>>> GetSettlementsAsync()
        => await _http.GetFromJsonAsync<ApiResult<List<SettlementDto>>>("api/billing/settlements")
           ?? ApiResult<List<SettlementDto>>.Fail("获取结算单失败");

    public async Task<ApiResult<SettlementDto>> RefundSettlementAsync(long settleId)
    {
        var resp = await _http.PostAsync($"api/billing/settlements/{settleId}/refund", null);
        return await resp.Content.ReadFromJsonAsync<ApiResult<SettlementDto>>() ?? ApiResult<SettlementDto>.Fail("退费失败");
    }

    public async Task<ApiResult<DailyCloseDto>> DailyCloseAsync()
    {
        var resp = await _http.PostAsync("api/billing/daily-close", null);
        return await resp.Content.ReadFromJsonAsync<ApiResult<DailyCloseDto>>() ?? ApiResult<DailyCloseDto>.Fail("日结失败");
    }

    // ---------- P1 门诊药房 FEFO ----------
    public async Task<ApiResult<List<PrescriptionDto>>> GetPharmacyPrescriptionsAsync(short status)
        => await _http.GetFromJsonAsync<ApiResult<List<PrescriptionDto>>>($"api/pharmacy/prescriptions?status={status}")
           ?? ApiResult<List<PrescriptionDto>>.Fail("获取药房队列失败");

    public async Task<ApiResult<List<StockBatchDto>>> GetStockBatchesAsync()
        => await _http.GetFromJsonAsync<ApiResult<List<StockBatchDto>>>("api/pharmacy/stock-batches")
           ?? ApiResult<List<StockBatchDto>>.Fail("获取批次库存失败");

    public async Task<ApiResult<string>> DispenseAsync(long prescId)
    {
        var resp = await _http.PostAsync($"api/pharmacy/dispense/{prescId}", null);
        return await resp.Content.ReadFromJsonAsync<ApiResult<string>>() ?? ApiResult<string>.Fail("发药失败");
    }

    public async Task<ApiResult<string>> ReturnDrugsAsync(long prescId)
    {
        var resp = await _http.PostAsync($"api/pharmacy/return/{prescId}", null);
        return await resp.Content.ReadFromJsonAsync<ApiResult<string>>() ?? ApiResult<string>.Fail("退药失败");
    }
}
