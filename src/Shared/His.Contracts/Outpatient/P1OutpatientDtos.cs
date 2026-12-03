namespace His.Contracts.Outpatient;

// ---------- EMPI 患者与过敏 ----------
public record PatientDto(
    long Id,
    string PatientNo,
    string Name,
    short Gender,
    DateTime BirthDate,
    string? PhoneMask,
    short FeeType,
    string? AllergySummary);

public record CreatePatientRequest(
    string Name,
    short Gender,
    string? Phone,
    short FeeType,
    string? AllergyGroupCode, // 如 PENICILLIN / SULFA / 空
    string? AllergyName);

// ---------- 排班与挂号 ----------
public record ScheduleDto(
    long Id,
    long CampusId,
    string CampusName,
    long DeptId,
    string DeptName,
    long DoctorId,
    string DoctorName,
    short TimeSlot,
    short RegType,
    decimal RegFee,
    int TotalQuota,
    int UsedQuota);

public record RegisterVisitRequest(long PatientId, long ScheduleId);

public record VisitDto(
    long Id,
    string VisitNo,
    long CampusId,
    string CampusName,
    long PatientId,
    string PatientName,
    string? AllergySummary,
    long DeptId,
    string DeptName,
    long DoctorId,
    string DoctorName,
    int QueueNo,
    short VisitStatus,
    DateTimeOffset RegTime,
    string? ChiefComplaint,
    string? MainDiagName)
{
    public string StatusText => VisitStatus switch
    {
        0 => "待诊",
        1 => "接诊中",
        2 => "已诊毕",
        3 => "已退号",
        _ => "未知"
    };
    public bool CanCancel => VisitStatus == 0;
}

// ---------- 合理用药与处方 ----------
public record PrescDetailInput(long ChargeItemId, decimal Quantity, string? Dosage, string? UsageFreq);

public record RxReviewItemHit(
    short Level, // 1:提示 2:警示 3:禁止拦截
    string RuleName,
    string DrugName,
    string Message,
    string SourceRef);

public record RxReviewResult(
    bool Passed,
    short MaxLevel,
    List<RxReviewItemHit> Hits);

public record SubmitConsultationRequest(
    long VisitId,
    string ChiefComplaint,
    string MainDiagCode,
    string MainDiagName,
    List<PrescDetailInput> Items,
    bool ConfirmWarnings = false);

public record SubmitConsultationResponse(
    long PrescriptionId,
    string PrescNo,
    decimal TotalAmount,
    long SignatureId,
    RxReviewResult Review);

public record PrescriptionDto(
    long Id,
    string PrescNo,
    long CampusId,
    long VisitId,
    long PatientId,
    string PatientName,
    string DeptName,
    string DoctorName,
    short Status,
    decimal TotalAmount,
    long? SignatureId,
    DateTimeOffset CreatedAt,
    List<PrescriptionDetailDto> Details)
{
    public string StatusText => Status switch
    {
        1 => "待收费",
        2 => "已收费·待发药",
        3 => "已发药",
        4 => "已退药·待退费",
        5 => "已退费红冲",
        _ => "作废"
    };
}

public record PrescriptionDetailDto(
    long Id,
    long ChargeItemId,
    long? DrugId,
    string ItemName,
    string? Spec,
    decimal Quantity,
    string Unit,
    decimal UnitPrice,
    decimal Amount);

// ---------- 收费、红冲、日结 ----------
public record PayPrescriptionRequest(long PrescriptionId, short PayChannel = 2);

public record SettlementDto(
    long Id,
    string SettleNo,
    long CampusId,
    string PatientName,
    long? PrescId,
    decimal TotalAmount,
    short PayChannel,
    short IsRefund,
    long? DailyCloseId,
    DateTimeOffset SettleTime)
{
    public string RefundLabel => IsRefund == 1 ? "红冲单" : "正结算";
    public bool CanRefund => IsRefund == 0;
}

public record DailyCloseDto(
    long Id,
    string CloseNo,
    decimal TotalIncome,
    decimal TotalRefund,
    decimal NetAmount,
    int SettleCount,
    DateTimeOffset CreatedAt);

// ---------- 药房批次库存 ----------
public record StockBatchDto(
    long Id,
    long CampusId,
    string WarehouseName,
    string DrugName,
    string BatchNo,
    DateTime ExpireDate,
    decimal QtyAvailable,
    decimal QtyFrozen);
