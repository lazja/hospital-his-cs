namespace His.Contracts.MasterData;

public record ChargeItemDto(
    long Id,
    string ItemCode,
    string ItemName,
    short ItemCategory,
    string FeeClassCode,
    string? MedicareStdCode,
    string? Spec,
    string Unit,
    decimal UnitPrice,
    string? PinyinCode,
    long DictVersion);

public record IcdDiagnosisDto(
    long Id,
    string IcdCode,
    string DiagName,
    string? PinyinCode,
    long DictVersion);

public record DictVersionDto(string DictName, long CurrentVersion, DateTimeOffset UpdatedAt);
