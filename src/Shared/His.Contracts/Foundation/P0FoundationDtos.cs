namespace His.Contracts.Foundation;

public record CampusDto(long Id, string CampusCode, string CampusName, string? Address, bool IsMain);

public record DepartmentDto(long Id, long CampusId, string DeptCode, string DeptName, short DeptType, string? PinyinCode);

public record CriticalAlertDto(
    long Id,
    long CampusId,
    short SourceType,
    long PatientId,
    string PatientName,
    string? WardName,
    string? BedNo,
    string ItemName,
    string ResultValue,
    string AlertDesc,
    DateTimeOffset ReportedAt,
    short Status,
    string? HandleNote,
    DateTimeOffset? DoctorHandleAt);

public record HandleCriticalAlertRequest(string HandleNote);

public record PkiSignRequest(string BizType, long BizId, string PlainContent);

public record PkiSignResponse(
    long SignatureId,
    string CertSerialNo,
    string PlainSm3Hash,
    string SignatureB64,
    DateTimeOffset SignedAt);

public record PkiVerifyResponse(
    long SignatureId,
    bool IsValid,
    string CertSerialNo,
    string PlainSm3Hash,
    DateTimeOffset SignedAt,
    string Message);

public record SecurityAuditLogDto(
    long Id,
    string TraceId,
    long? CampusId,
    long StaffId,
    string ActionType,
    string? TargetTable,
    long? TargetId,
    string PrevHash,
    string RecordHash,
    DateTimeOffset CreatedAt);

public record AuditChainVerifyResponse(
    bool IsIntact,
    int CheckedCount,
    long? BrokenAtId,
    string Message);
