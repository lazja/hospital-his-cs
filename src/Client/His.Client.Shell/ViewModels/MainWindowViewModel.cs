using System.Collections.ObjectModel;
using System.IO;
using System.Text.Json;
using Avalonia;
using Avalonia.Styling;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using His.Client.Shell.Services;
using His.Contracts.Auth;
using His.Contracts.Foundation;
using His.Contracts.MasterData;
using His.Contracts.Outpatient;

namespace His.Client.Shell.ViewModels;

public record DraftRxLine(long ChargeItemId, string ItemName, string? Spec, decimal Quantity, decimal UnitPrice)
{
    public decimal Amount => Math.Round(Quantity * UnitPrice, 2);
}

public record CmdPaletteItem(string Title, string Hint, string TargetPage);

public partial class MainWindowViewModel : ObservableObject
{
    private HisApiClient _api = new();
    private bool _suppressScopeRefresh;

    // 登录与全局状态
    [ObservableProperty] private string _serverUrl = LoadDefaultServerUrl();
    [ObservableProperty] private string _username = "admin";
    [ObservableProperty] private string _password = "Admin@123";
    [ObservableProperty] private bool _isLoggedIn;
    [ObservableProperty] private bool _isDarkTheme;
    [ObservableProperty] private string _themeButtonText = "🌙 暗色";
    [ObservableProperty] private int _selectedDensityIndex = 1;
    [ObservableProperty] private bool _isSidebarCollapsed;
    [ObservableProperty] private double _sidebarWidth = 204;
    [ObservableProperty] private string _currentUserDisplay = string.Empty;
    [ObservableProperty] private string _currentUserAvatarChar = "医";
    [ObservableProperty] private string _permSummaryText = string.Empty;
    [ObservableProperty] private string _statusMessage = "就绪 · 请登录澄心 HIS v2.1";
    [ObservableProperty] private StaffScopeDto? _selectedScope;
    [ObservableProperty] private string _activePage = "op_doctor";

    // Ctrl+K 命令面板
    [ObservableProperty] private bool _isCmdPaletteOpen;
    [ObservableProperty] private string _cmdSearchText = string.Empty;
    private readonly List<CmdPaletteItem> _allCommands =
    [
        new("🩺 切换至：门诊医生站（三栏式 + 合理用药）", "临床", "op_doctor"),
        new("🏥 切换至：门诊挂号与 EMPI 建档", "临床", "op_reg"),
        new("💳 切换至：门诊收费、红冲与日结", "财务", "billing"),
        new("💊 切换至：门诊药房（FEFO 批次发药）", "药房", "pharmacy"),
        new("📚 切换至：全院统一字典中心", "主数据", "dict"),
        new("🔐 切换至：SM2-PKI 国密电子签名台", "安全", "pki"),
        new("🛡️ 切换至：等保三级安全审计", "审计", "audit")
    ];
    public ObservableCollection<CmdPaletteItem> FilteredCommands { get; } = [];

    // 警示弹窗（合理用药拦截 / 业务校验）
    [ObservableProperty] private bool _isAlertModalOpen;
    [ObservableProperty] private string _alertModalTitle = string.Empty;
    [ObservableProperty] private string _alertModalMessage = string.Empty;

    private static string LoadDefaultServerUrl()
    {
        const string fallback = "http://127.0.0.1:5080";
        foreach (var fileName in new[] { "appsettings.Local.json", "appsettings.json" })
        {
            try
            {
                var cfgPath = Path.Combine(AppContext.BaseDirectory, fileName);
                if (!File.Exists(cfgPath)) continue;
                using var doc = JsonDocument.Parse(File.ReadAllText(cfgPath));
                if (doc.RootElement.TryGetProperty("ServerUrl", out var prop) && !string.IsNullOrWhiteSpace(prop.GetString()))
                    return prop.GetString()!.Trim();
            }
            catch { }
        }
        return fallback;
    }

    // 页面激活计算属性
    public bool IsOpRegPage => ActivePage == "op_reg";
    public bool IsOpDoctorPage => ActivePage == "op_doctor";
    public bool IsBillingPage => ActivePage == "billing";
    public bool IsPharmacyPage => ActivePage == "pharmacy";
    public bool IsDictPage => ActivePage == "dict";
    public bool IsPkiPage => ActivePage == "pki";
    public bool IsAuditPage => ActivePage == "audit";

    partial void OnActivePageChanged(string value)
    {
        OnPropertyChanged(nameof(IsOpRegPage));
        OnPropertyChanged(nameof(IsOpDoctorPage));
        OnPropertyChanged(nameof(IsBillingPage));
        OnPropertyChanged(nameof(IsPharmacyPage));
        OnPropertyChanged(nameof(IsDictPage));
        OnPropertyChanged(nameof(IsPkiPage));
        OnPropertyChanged(nameof(IsAuditPage));
    }

    partial void OnCmdSearchTextChanged(string value) => RefreshFilteredCommands();

    private void RefreshFilteredCommands()
    {
        FilteredCommands.Clear();
        var kw = (CmdSearchText ?? "").Trim();
        foreach (var c in _allCommands.Where(x => string.IsNullOrEmpty(kw) || x.Title.Contains(kw, StringComparison.OrdinalIgnoreCase)))
            FilteredCommands.Add(c);
    }

    [RelayCommand]
    private void ToggleSidebar()
    {
        IsSidebarCollapsed = !IsSidebarCollapsed;
        SidebarWidth = IsSidebarCollapsed ? 60 : 204;
    }

    [RelayCommand]
    private void OpenCmdPalette()
    {
        if (!IsLoggedIn) return;
        CmdSearchText = string.Empty;
        RefreshFilteredCommands();
        IsCmdPaletteOpen = true;
    }

    [RelayCommand] private void CloseCmdPalette() => IsCmdPaletteOpen = false;

    [RelayCommand]
    private async Task ExecuteCmdPaletteItemAsync(CmdPaletteItem? item)
    {
        if (item is null) return;
        IsCmdPaletteOpen = false;
        await SwitchPageAsync(item.TargetPage);
    }

    // P0 数据集
    [ObservableProperty] private string _searchKeyword = string.Empty;
    public ObservableCollection<StaffScopeDto> Scopes { get; } = [];
    public ObservableCollection<ChargeItemDto> ChargeItems { get; } = [];
    public ObservableCollection<CriticalAlertDto> PendingCriticalAlerts { get; } = [];
    [ObservableProperty] private int _pendingCriticalCount;
    [ObservableProperty] private bool _isCriticalModalOpen;
    [ObservableProperty] private CriticalAlertDto? _selectedCriticalAlert;
    [ObservableProperty] private string _criticalHandleNote = string.Empty;
    [ObservableProperty] private string _pkiPlainText = "患者王建国，主诉反复胸闷3月加重1周，诊断：不稳定型心绞痛（I20.000）。";
    [ObservableProperty] private string _pkiResultText = "尚未签名";
    [ObservableProperty] private long _lastSignatureId;
    public ObservableCollection<SecurityAuditLogDto> AuditLogs { get; } = [];
    [ObservableProperty] private string _auditVerifySummary = "点击“校验 SM3 哈希链”验证全库审计完整性";

    // P1 计数角标
    [ObservableProperty] private int _waitingQueueCount;
    [ObservableProperty] private int _pendingPayCount;
    [ObservableProperty] private int _pendingDispenseCount;

    // P1-1 门诊挂号与 EMPI
    [ObservableProperty] private string _newPatientName = string.Empty;
    [ObservableProperty] private string _newPatientPhone = string.Empty;
    [ObservableProperty] private int _newPatientGenderIndex;
    [ObservableProperty] private string _newPatientAllergyCode = string.Empty;
    [ObservableProperty] private string _newPatientAllergyName = string.Empty;
    [ObservableProperty] private string _patientSearchKeyword = string.Empty;
    [ObservableProperty] private PatientDto? _selectedPatient;
    [ObservableProperty] private ScheduleDto? _selectedSchedule;
    public ObservableCollection<PatientDto> Patients { get; } = [];
    public ObservableCollection<ScheduleDto> TodaySchedules { get; } = [];
    public ObservableCollection<VisitDto> TodayVisits { get; } = [];

    // P1-2 门诊医生站与合理用药
    [ObservableProperty] private VisitDto? _selectedConsultVisit;
    [ObservableProperty] private string _consultChiefComplaint = "反复胸闷、心悸 3 月，活动后加重 1 周";
    [ObservableProperty] private string _consultHpi = "患者3月前无明显诱因出现活动后胸闷，休息3-5分钟可缓解；近1周发作频次增加，今日来我院心内科门诊复诊。";
    [ObservableProperty] private string _consultDiagCode = "I20.000";
    [ObservableProperty] private string _consultDiagName = "不稳定型心绞痛";
    [ObservableProperty] private string _rxSearchKeyword = string.Empty;
    [ObservableProperty] private ChargeItemDto? _selectedRxItem;
    [ObservableProperty] private decimal _rxQuantity = 1;
    [ObservableProperty] private decimal _draftRxTotal;
    public ObservableCollection<VisitDto> DoctorQueue { get; } = [];
    public ObservableCollection<ChargeItemDto> RxSearchResults { get; } = [];
    public ObservableCollection<DraftRxLine> DraftRxLines { get; } = [];

    // P1-3 收费、红冲与日结
    public ObservableCollection<PrescriptionDto> PendingPayPrescriptions { get; } = [];
    public ObservableCollection<SettlementDto> TodaySettlements { get; } = [];

    // P1-4 门诊药房 FEFO
    public ObservableCollection<PrescriptionDto> PendingDispensePrescriptions { get; } = [];
    public ObservableCollection<PrescriptionDto> DispensedPrescriptions { get; } = [];
    public ObservableCollection<StockBatchDto> StockBatches { get; } = [];

    private void ShowAlert(string title, string msg)
    {
        AlertModalTitle = title;
        AlertModalMessage = msg;
        IsAlertModalOpen = true;
    }

    [RelayCommand] private void CloseAlertModal() => IsAlertModalOpen = false;

    [RelayCommand]
    private void ToggleTheme()
    {
        IsDarkTheme = !IsDarkTheme;
        if (Application.Current is not null)
            Application.Current.RequestedThemeVariant = IsDarkTheme ? ThemeVariant.Dark : ThemeVariant.Light;
        ThemeButtonText = IsDarkTheme ? "☀️ 浅色" : "🌙 暗色";
    }

    [RelayCommand]
    private async Task LoginAsync()
    {
        try
        {
            StatusMessage = $"正在连接 {ServerUrl} ...";
            _api = new HisApiClient(ServerUrl);
            var res = await _api.LoginAsync(Username.Trim(), Password);
            if (!res.Success || res.Data is null) { StatusMessage = $"登录失败：{res.Message}"; return; }

            _api.SetToken(res.Data.AccessToken);
            CurrentUserDisplay = $"{res.Data.RealName} · {res.Data.EmpNo}";
            CurrentUserAvatarChar = string.IsNullOrWhiteSpace(res.Data.RealName) ? "医" : res.Data.RealName[..1];

            _suppressScopeRefresh = true;
            Scopes.Clear();
            foreach (var s in res.Data.Scopes) Scopes.Add(s);
            SelectedScope = Scopes.FirstOrDefault();
            _suppressScopeRefresh = false;

            PermSummaryText = $"有效权限 {res.Data.EffectivePermissions.Count} 项";
            IsLoggedIn = true;
            ActivePage = "op_doctor";
            StatusMessage = $"已登录：{res.Data.RealName}（SM3 安全审计链已记录）";

            await Task.WhenAll(LoadDoctorQueueAsync(), LoadBillingDataAsync(), LoadPharmacyDataAsync(), RefreshCriticalAlertsAsync());
        }
        catch (Exception ex) { StatusMessage = $"连接服务端失败：{ex.Message}"; }
    }

    partial void OnSelectedScopeChanged(StaffScopeDto? value)
    {
        if (_suppressScopeRefresh || value is null || !IsLoggedIn) return;
        _ = RefreshPermissionsForScopeAsync(value);
    }

    private async Task RefreshPermissionsForScopeAsync(StaffScopeDto scope)
    {
        var res = await _api.GetEffectivePermissionsAsync(scope.DeptId);
        if (res.Success && res.Data is not null)
        {
            PermSummaryText = $"有效权限 {res.Data.Count} 项";
            StatusMessage = $"已切换院区/科室：{scope.CampusName} · {scope.DeptName} [{scope.RoleName}]";
        }
    }

    [RelayCommand]
    private void Logout()
    {
        _api.SetToken(null);
        IsLoggedIn = false;
        StatusMessage = "已安全退出登录";
    }

    [RelayCommand]
    private async Task SwitchPageAsync(string page)
    {
        ActivePage = page;
        switch (page)
        {
            case "op_reg": await LoadOpRegDataAsync(); break;
            case "op_doctor": await LoadDoctorQueueAsync(); break;
            case "billing": await LoadBillingDataAsync(); break;
            case "pharmacy": await LoadPharmacyDataAsync(); break;
            case "dict": await SearchChargeItemsAsync(); break;
            case "audit": await LoadAuditLogsAsync(); break;
        }
    }

    // ---------- P1-1 门诊挂号与 EMPI ----------
    [RelayCommand]
    private async Task LoadOpRegDataAsync()
    {
        var pRes = await _api.SearchPatientsAsync(PatientSearchKeyword);
        if (pRes.Success && pRes.Data is not null)
        {
            Patients.Clear();
            foreach (var p in pRes.Data) Patients.Add(p);
            SelectedPatient ??= Patients.FirstOrDefault();
        }
        var sRes = await _api.GetTodaySchedulesAsync();
        if (sRes.Success && sRes.Data is not null)
        {
            TodaySchedules.Clear();
            foreach (var s in sRes.Data) TodaySchedules.Add(s);
            SelectedSchedule ??= TodaySchedules.FirstOrDefault();
        }
        var vRes = await _api.GetTodayVisitsAsync();
        if (vRes.Success && vRes.Data is not null)
        {
            TodayVisits.Clear();
            foreach (var v in vRes.Data) TodayVisits.Add(v);
        }
    }

    [RelayCommand]
    private async Task CreatePatientAsync()
    {
        if (string.IsNullOrWhiteSpace(NewPatientName)) { StatusMessage = "请输入患者姓名"; return; }
        var res = await _api.CreatePatientAsync(new CreatePatientRequest(
            NewPatientName.Trim(), (short)(NewPatientGenderIndex + 1), NewPatientPhone.Trim(), 2,
            string.IsNullOrWhiteSpace(NewPatientAllergyCode) ? null : NewPatientAllergyCode.Trim(),
            string.IsNullOrWhiteSpace(NewPatientAllergyName) ? null : NewPatientAllergyName.Trim()));
        if (res.Success && res.Data is not null)
        {
            NewPatientName = NewPatientPhone = NewPatientAllergyCode = NewPatientAllergyName = string.Empty;
            await LoadOpRegDataAsync();
            SelectedPatient = Patients.FirstOrDefault(p => p.Id == res.Data.Id);
            StatusMessage = $"建档成功：{res.Data.Name}（{res.Data.PatientNo}）";
        }
        else ShowAlert("建档失败", res.Message);
    }

    [RelayCommand]
    private async Task RegisterVisitAsync()
    {
        if (SelectedPatient is null || SelectedSchedule is null) { StatusMessage = "请先选择患者和今日排班"; return; }
        var res = await _api.RegisterVisitAsync(SelectedPatient.Id, SelectedSchedule.Id);
        if (res.Success && res.Data is not null)
        {
            StatusMessage = $"挂号成功：{res.Data.PatientName} → {res.Data.CampusName}·{res.Data.DeptName} {res.Data.QueueNo}号";
            await Task.WhenAll(LoadOpRegDataAsync(), LoadDoctorQueueAsync());
        }
        else ShowAlert("挂号失败", res.Message);
    }

    [RelayCommand]
    private async Task CancelVisitAsync(VisitDto? visit)
    {
        if (visit is null) return;
        var res = await _api.CancelVisitAsync(visit.Id);
        StatusMessage = res.Success ? (res.Data ?? "已退号") : res.Message;
        await LoadOpRegDataAsync();
    }

    // ---------- P1-2 门诊医生站与合理用药 ----------
    [RelayCommand]
    private async Task LoadDoctorQueueAsync()
    {
        var qRes = await _api.GetDoctorQueueAsync();
        if (qRes.Success && qRes.Data is not null)
        {
            DoctorQueue.Clear();
            foreach (var v in qRes.Data) DoctorQueue.Add(v);
            WaitingQueueCount = DoctorQueue.Count(x => x.VisitStatus < 2);
            SelectedConsultVisit ??= DoctorQueue.FirstOrDefault(x => x.VisitStatus < 2) ?? DoctorQueue.FirstOrDefault();
        }
        await SearchRxItemsAsync();
    }

    [RelayCommand]
    private async Task CallPatientAsync()
    {
        if (SelectedConsultVisit is null) return;
        var res = await _api.CallPatientAsync(SelectedConsultVisit.Id);
        StatusMessage = res.Success ? (res.Data ?? "已叫号") : res.Message;
        await LoadDoctorQueueAsync();
    }

    [RelayCommand]
    private async Task CallNextPatientAsync()
    {
        var next = DoctorQueue.FirstOrDefault(x => x.VisitStatus == 0) ?? DoctorQueue.FirstOrDefault();
        if (next is null) { StatusMessage = "当前候诊队列为空，请先去“门诊挂号”挂一个号"; return; }
        SelectedConsultVisit = next;
        await CallPatientAsync();
    }

    [RelayCommand]
    private async Task SearchRxItemsAsync()
    {
        var res = await _api.SearchChargeItemsAsync(RxSearchKeyword);
        if (res.Success && res.Data is not null)
        {
            RxSearchResults.Clear();
            foreach (var i in res.Data.Where(x => x.ItemCategory <= 5)) RxSearchResults.Add(i);
            SelectedRxItem = RxSearchResults.FirstOrDefault();
        }
    }

    [RelayCommand]
    private void AddDraftRxLine()
    {
        if (SelectedRxItem is null) return;
        DraftRxLines.Add(new DraftRxLine(SelectedRxItem.Id, SelectedRxItem.ItemName, SelectedRxItem.Spec, Math.Max(1, RxQuantity), SelectedRxItem.UnitPrice));
        DraftRxTotal = DraftRxLines.Sum(x => x.Amount);
    }

    [RelayCommand]
    private void QuickAddAspirinBundle()
    {
        var asp = RxSearchResults.FirstOrDefault(x => x.ItemCode == "DRG001");
        var atf = RxSearchResults.FirstOrDefault(x => x.ItemCode == "DRG002");
        if (asp is not null) DraftRxLines.Add(new DraftRxLine(asp.Id, asp.ItemName, asp.Spec, 1, asp.UnitPrice));
        if (atf is not null) DraftRxLines.Add(new DraftRxLine(atf.Id, atf.ItemName, atf.Spec, 2, atf.UnitPrice));
        DraftRxTotal = DraftRxLines.Sum(x => x.Amount);
        StatusMessage = "已一键导入“冠心病二级预防协定处方组套”";
    }

    [RelayCommand]
    private void QuickAddAmoxicillinTest()
    {
        var amx = RxSearchResults.FirstOrDefault(x => x.ItemCode == "DRG004");
        if (amx is not null)
        {
            DraftRxLines.Add(new DraftRxLine(amx.Id, amx.ItemName, amx.Spec, 1, amx.UnitPrice));
            DraftRxTotal = DraftRxLines.Sum(x => x.Amount);
            StatusMessage = "已加入阿莫西林胶囊 — 点击右下角“F5 签名并提交”即可实测合理用药禁止级拦截！";
        }
    }

    [RelayCommand]
    private void RemoveDraftRxLine(DraftRxLine? line)
    {
        if (line is null) return;
        DraftRxLines.Remove(line);
        DraftRxTotal = DraftRxLines.Sum(x => x.Amount);
    }

    [RelayCommand]
    private async Task SubmitConsultationAsync()
    {
        if (SelectedConsultVisit is null || DraftRxLines.Count == 0) { StatusMessage = "请选择接诊患者并至少添加一项药品"; return; }
        var req = new SubmitConsultationRequest(
            SelectedConsultVisit.Id, ConsultChiefComplaint, ConsultDiagCode, ConsultDiagName,
            DraftRxLines.Select(x => new PrescDetailInput(x.ChargeItemId, x.Quantity, "常规", "口服/qd")).ToList(),
            ConfirmWarnings: true);

        var res = await _api.SubmitConsultationAsync(req);
        if (!res.Success)
        {
            ShowAlert("🛑 合理用药审查拦截（禁止级）", res.Message);
            StatusMessage = res.Message;
            return;
        }
        DraftRxLines.Clear();
        DraftRxTotal = 0;
        StatusMessage = $"诊毕成功！处方 {res.Data!.PrescNo}（¥{res.Data.TotalAmount:F2}）已通过审方并完成 SM2 签名（存证:{res.Data.SignatureId}）";
        await Task.WhenAll(LoadDoctorQueueAsync(), LoadBillingDataAsync());
    }

    // ---------- P1-3 收费、红冲与日结 ----------
    [RelayCommand]
    private async Task LoadBillingDataAsync()
    {
        var pRes = await _api.GetPendingPayPrescriptionsAsync();
        if (pRes.Success && pRes.Data is not null)
        {
            PendingPayPrescriptions.Clear();
            foreach (var p in pRes.Data) PendingPayPrescriptions.Add(p);
            PendingPayCount = PendingPayPrescriptions.Count;
        }
        var sRes = await _api.GetSettlementsAsync();
        if (sRes.Success && sRes.Data is not null)
        {
            TodaySettlements.Clear();
            foreach (var s in sRes.Data) TodaySettlements.Add(s);
        }
    }

    [RelayCommand]
    private async Task PayPrescriptionAsync(PrescriptionDto? presc)
    {
        if (presc is null) return;
        var res = await _api.PayPrescriptionAsync(presc.Id, payChannel: 2);
        if (res.Success && res.Data is not null)
        {
            StatusMessage = $"收费成功：{res.Data.SettleNo}（¥{res.Data.TotalAmount:F2}），已推送至门诊药房待发药";
            await Task.WhenAll(LoadBillingDataAsync(), LoadPharmacyDataAsync());
        }
        else ShowAlert("收费失败", res.Message);
    }

    [RelayCommand]
    private async Task RefundSettlementAsync(SettlementDto? settle)
    {
        if (settle is null) return;
        var res = await _api.RefundSettlementAsync(settle.Id);
        if (res.Success && res.Data is not null)
        {
            StatusMessage = $"退费红冲成功：{res.Data.SettleNo}（¥{res.Data.TotalAmount:F2}）";
            await LoadBillingDataAsync();
        }
        else ShowAlert("退费红冲受限", res.Message);
    }

    [RelayCommand]
    private async Task DailyCloseAsync()
    {
        var res = await _api.DailyCloseAsync();
        if (res.Success && res.Data is not null)
        {
            ShowAlert("班次日结完成", $"日结单号：{res.Data.CloseNo}\n汇总笔数：{res.Data.SettleCount} 笔\n总收入：¥{res.Data.TotalIncome:F2}\n总退费：¥{res.Data.TotalRefund:F2}\n实缴净额：¥{res.Data.NetAmount:F2}");
            await LoadBillingDataAsync();
        }
        else ShowAlert("日结提示", res.Message);
    }

    // ---------- P1-4 门诊药房 FEFO ----------
    [RelayCommand]
    private async Task LoadPharmacyDataAsync()
    {
        var p2 = await _api.GetPharmacyPrescriptionsAsync(2);
        if (p2.Success && p2.Data is not null)
        {
            PendingDispensePrescriptions.Clear();
            foreach (var x in p2.Data) PendingDispensePrescriptions.Add(x);
            PendingDispenseCount = PendingDispensePrescriptions.Count;
        }
        var p3 = await _api.GetPharmacyPrescriptionsAsync(3);
        if (p3.Success && p3.Data is not null) { DispensedPrescriptions.Clear(); foreach (var x in p3.Data) DispensedPrescriptions.Add(x); }
        var sb = await _api.GetStockBatchesAsync();
        if (sb.Success && sb.Data is not null) { StockBatches.Clear(); foreach (var x in sb.Data) StockBatches.Add(x); }
    }

    [RelayCommand]
    private async Task DispensePrescriptionAsync(PrescriptionDto? presc)
    {
        if (presc is null) return;
        var res = await _api.DispenseAsync(presc.Id);
        if (res.Success) { StatusMessage = res.Data ?? "发药成功"; await LoadPharmacyDataAsync(); }
        else ShowAlert("发药失败", res.Message);
    }

    [RelayCommand]
    private async Task ReturnPrescriptionDrugsAsync(PrescriptionDto? presc)
    {
        if (presc is null) return;
        var res = await _api.ReturnDrugsAsync(presc.Id);
        if (res.Success) { StatusMessage = res.Data ?? "退药成功"; await LoadPharmacyDataAsync(); }
        else ShowAlert("退药失败", res.Message);
    }

    // ---------- P0 字典 / 危急值 / PKI / 审计 ----------
    [RelayCommand]
    private async Task SearchChargeItemsAsync()
    {
        var res = await _api.SearchChargeItemsAsync(SearchKeyword);
        if (res.Success && res.Data is not null) { ChargeItems.Clear(); foreach (var item in res.Data) ChargeItems.Add(item); }
    }

    [RelayCommand]
    private async Task RefreshCriticalAlertsAsync()
    {
        try
        {
            var res = await _api.GetCriticalAlertsAsync(status: 0);
            if (res.Success && res.Data is not null)
            {
                PendingCriticalAlerts.Clear();
                foreach (var a in res.Data) PendingCriticalAlerts.Add(a);
                PendingCriticalCount = PendingCriticalAlerts.Count;
                SelectedCriticalAlert = PendingCriticalAlerts.FirstOrDefault();
            }
        }
        catch { }
    }

    [RelayCommand] private void OpenCriticalModal() { SelectedCriticalAlert = PendingCriticalAlerts.FirstOrDefault(); if (SelectedCriticalAlert is not null) IsCriticalModalOpen = true; }
    [RelayCommand] private void CloseCriticalModal() => IsCriticalModalOpen = false;

    [RelayCommand]
    private async Task ConfirmHandleCriticalAsync()
    {
        if (SelectedCriticalAlert is null || string.IsNullOrWhiteSpace(CriticalHandleNote)) return;
        var res = await _api.HandleCriticalAlertAsync(SelectedCriticalAlert.Id, CriticalHandleNote);
        if (res.Success) { CriticalHandleNote = string.Empty; IsCriticalModalOpen = false; StatusMessage = res.Data ?? "已闭环"; await RefreshCriticalAlertsAsync(); }
    }

    [RelayCommand]
    private async Task SignPkiDemoAsync()
    {
        var res = await _api.SignAsync("EMR_DEMO", DateTimeOffset.UtcNow.ToUnixTimeSeconds(), PkiPlainText);
        if (res.Success && res.Data is not null)
        {
            LastSignatureId = res.Data.SignatureId;
            PkiResultText = $"✓ SM2 签名成功！\n存证 ID：{res.Data.SignatureId}\n证书：{res.Data.CertSerialNo}\nSM3：{res.Data.PlainSm3Hash}";
        }
    }

    [RelayCommand]
    private async Task VerifyPkiDemoAsync()
    {
        if (LastSignatureId <= 0) return;
        var res = await _api.VerifyAsync(LastSignatureId, PkiPlainText);
        if (res.Success && res.Data is not null) PkiResultText = $"{(res.Data.IsValid ? "✅ 验签通过" : "❌ 验签失败")}：{res.Data.Message}";
    }

    [RelayCommand]
    private async Task LoadAuditLogsAsync()
    {
        var res = await _api.GetAuditLogsAsync();
        if (res.Success && res.Data is not null) { AuditLogs.Clear(); foreach (var l in res.Data) AuditLogs.Add(l); }
    }

    [RelayCommand]
    private async Task VerifyAuditChainAsync()
    {
        var res = await _api.VerifyAuditChainAsync();
        if (res.Success && res.Data is not null) AuditVerifySummary = $"{(res.Data.IsIntact ? "✅ 完整无篡改" : "❌ 断链")} — {res.Data.Message}";
    }
}
