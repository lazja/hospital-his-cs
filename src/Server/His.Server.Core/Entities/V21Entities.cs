using SqlSugar;

namespace His.Server.Core.Entities;

[SugarTable("identity.campus")]
public class CampusEntity
{
    [SugarColumn(IsPrimaryKey = true, ColumnName = "id")] public long Id { get; set; }
    [SugarColumn(ColumnName = "hospital_id")] public long HospitalId { get; set; }
    [SugarColumn(ColumnName = "campus_code")] public string CampusCode { get; set; } = "";
    [SugarColumn(ColumnName = "campus_name")] public string CampusName { get; set; } = "";
    [SugarColumn(ColumnName = "address")] public string? Address { get; set; }
    [SugarColumn(ColumnName = "is_main")] public short IsMain { get; set; }
    [SugarColumn(ColumnName = "is_enabled")] public short IsEnabled { get; set; } = 1;
    [SugarColumn(ColumnName = "is_deleted")] public short IsDeleted { get; set; }
}

[SugarTable("identity.department")]
public class DepartmentEntity
{
    [SugarColumn(IsPrimaryKey = true, ColumnName = "id")] public long Id { get; set; }
    [SugarColumn(ColumnName = "campus_id")] public long CampusId { get; set; }
    [SugarColumn(ColumnName = "dept_code")] public string DeptCode { get; set; } = "";
    [SugarColumn(ColumnName = "dept_name")] public string DeptName { get; set; } = "";
    [SugarColumn(ColumnName = "dept_type")] public short DeptType { get; set; }
    [SugarColumn(ColumnName = "pinyin_code")] public string? PinyinCode { get; set; }
    [SugarColumn(ColumnName = "is_enabled")] public short IsEnabled { get; set; } = 1;
    [SugarColumn(ColumnName = "is_deleted")] public short IsDeleted { get; set; }
}

[SugarTable("identity.staff")]
public class StaffEntity
{
    [SugarColumn(IsPrimaryKey = true, ColumnName = "id")] public long Id { get; set; }
    [SugarColumn(ColumnName = "emp_no")] public string EmpNo { get; set; } = "";
    [SugarColumn(ColumnName = "username")] public string Username { get; set; } = "";
    [SugarColumn(ColumnName = "password_hash")] public string PasswordHash { get; set; } = "";
    [SugarColumn(ColumnName = "real_name")] public string RealName { get; set; } = "";
    [SugarColumn(ColumnName = "title_level")] public short TitleLevel { get; set; } = 1;
    [SugarColumn(ColumnName = "is_enabled")] public short IsEnabled { get; set; } = 1;
    [SugarColumn(ColumnName = "is_deleted")] public short IsDeleted { get; set; }
}

[SugarTable("identity.role")]
public class RoleEntity
{
    [SugarColumn(IsPrimaryKey = true, ColumnName = "id")] public long Id { get; set; }
    [SugarColumn(ColumnName = "role_code")] public string RoleCode { get; set; } = "";
    [SugarColumn(ColumnName = "role_name")] public string RoleName { get; set; } = "";
    [SugarColumn(ColumnName = "role_category")] public short RoleCategory { get; set; } = 1;
    [SugarColumn(ColumnName = "is_enabled")] public short IsEnabled { get; set; } = 1;
    [SugarColumn(ColumnName = "is_deleted")] public short IsDeleted { get; set; }
}

[SugarTable("identity.permission")]
public class PermissionEntity
{
    [SugarColumn(IsPrimaryKey = true, ColumnName = "id")] public long Id { get; set; }
    [SugarColumn(ColumnName = "perm_code")] public string PermCode { get; set; } = "";
    [SugarColumn(ColumnName = "perm_name")] public string PermName { get; set; } = "";
    [SugarColumn(ColumnName = "module_name")] public string ModuleName { get; set; } = "";
    [SugarColumn(ColumnName = "sort_no")] public int SortNo { get; set; }
}

[SugarTable("identity.role_permission")]
public class RolePermissionEntity
{
    [SugarColumn(IsPrimaryKey = true, ColumnName = "id")] public long Id { get; set; }
    [SugarColumn(ColumnName = "role_id")] public long RoleId { get; set; }
    [SugarColumn(ColumnName = "perm_code")] public string PermCode { get; set; } = "";
}

[SugarTable("identity.staff_scope")]
public class StaffScopeEntity
{
    [SugarColumn(IsPrimaryKey = true, ColumnName = "id")] public long Id { get; set; }
    [SugarColumn(ColumnName = "staff_id")] public long StaffId { get; set; }
    [SugarColumn(ColumnName = "campus_id")] public long CampusId { get; set; }
    [SugarColumn(ColumnName = "dept_id")] public long DeptId { get; set; }
    [SugarColumn(ColumnName = "role_id")] public long RoleId { get; set; }
    [SugarColumn(ColumnName = "is_default")] public short IsDefault { get; set; }
}

[SugarTable("identity.staff_permission_override")]
public class StaffPermOverrideEntity
{
    [SugarColumn(IsPrimaryKey = true, ColumnName = "id")] public long Id { get; set; }
    [SugarColumn(ColumnName = "staff_id")] public long StaffId { get; set; }
    [SugarColumn(ColumnName = "perm_code")] public string PermCode { get; set; } = "";
    [SugarColumn(ColumnName = "effect")] public short Effect { get; set; }
}

[SugarTable("masterdata.charge_item")]
public class ChargeItemEntity
{
    [SugarColumn(IsPrimaryKey = true, ColumnName = "id")] public long Id { get; set; }
    [SugarColumn(ColumnName = "item_code")] public string ItemCode { get; set; } = "";
    [SugarColumn(ColumnName = "item_name")] public string ItemName { get; set; } = "";
    [SugarColumn(ColumnName = "item_category")] public short ItemCategory { get; set; }
    [SugarColumn(ColumnName = "fee_class_code")] public string FeeClassCode { get; set; } = "";
    [SugarColumn(ColumnName = "medicare_std_code")] public string? MedicareStdCode { get; set; }
    [SugarColumn(ColumnName = "spec")] public string? Spec { get; set; }
    [SugarColumn(ColumnName = "unit")] public string Unit { get; set; } = "";
    [SugarColumn(ColumnName = "unit_price")] public decimal UnitPrice { get; set; }
    [SugarColumn(ColumnName = "pinyin_code")] public string? PinyinCode { get; set; }
    [SugarColumn(ColumnName = "wubi_code")] public string? WubiCode { get; set; }
    [SugarColumn(ColumnName = "dict_version")] public long DictVersion { get; set; } = 1;
    [SugarColumn(ColumnName = "is_enabled")] public short IsEnabled { get; set; } = 1;
    [SugarColumn(ColumnName = "is_deleted")] public short IsDeleted { get; set; }
}

[SugarTable("masterdata.dict_version")]
public class DictVersionEntity
{
    [SugarColumn(IsPrimaryKey = true, ColumnName = "dict_name")] public string DictName { get; set; } = "";
    [SugarColumn(ColumnName = "current_version")] public long CurrentVersion { get; set; }
    [SugarColumn(ColumnName = "updated_at")] public DateTimeOffset UpdatedAt { get; set; }
}

[SugarTable("orders.critical_value_alert")]
public class CriticalValueAlertEntity
{
    [SugarColumn(IsPrimaryKey = true, ColumnName = "id")] public long Id { get; set; }
    [SugarColumn(ColumnName = "campus_id")] public long CampusId { get; set; }
    [SugarColumn(ColumnName = "source_type")] public short SourceType { get; set; }
    [SugarColumn(ColumnName = "patient_id")] public long PatientId { get; set; }
    [SugarColumn(ColumnName = "patient_name")] public string PatientName { get; set; } = "";
    [SugarColumn(ColumnName = "visit_type")] public short VisitType { get; set; }
    [SugarColumn(ColumnName = "visit_id")] public long VisitId { get; set; }
    [SugarColumn(ColumnName = "dept_id")] public long DeptId { get; set; }
    [SugarColumn(ColumnName = "ward_name")] public string? WardName { get; set; }
    [SugarColumn(ColumnName = "bed_no")] public string? BedNo { get; set; }
    [SugarColumn(ColumnName = "item_name")] public string ItemName { get; set; } = "";
    [SugarColumn(ColumnName = "result_value")] public string ResultValue { get; set; } = "";
    [SugarColumn(ColumnName = "alert_desc")] public string AlertDesc { get; set; } = "";
    [SugarColumn(ColumnName = "reporter_id")] public long ReporterId { get; set; }
    [SugarColumn(ColumnName = "reported_at")] public DateTimeOffset ReportedAt { get; set; }
    [SugarColumn(ColumnName = "doctor_handle_by")] public long? DoctorHandleBy { get; set; }
    [SugarColumn(ColumnName = "doctor_handle_at")] public DateTimeOffset? DoctorHandleAt { get; set; }
    [SugarColumn(ColumnName = "handle_note")] public string? HandleNote { get; set; }
    [SugarColumn(ColumnName = "status")] public short Status { get; set; }
}

[SugarTable("pki.certificate")]
public class PkiCertificateEntity
{
    [SugarColumn(IsPrimaryKey = true, ColumnName = "id")] public long Id { get; set; }
    [SugarColumn(ColumnName = "staff_id")] public long StaffId { get; set; }
    [SugarColumn(ColumnName = "serial_no")] public string SerialNo { get; set; } = "";
    [SugarColumn(ColumnName = "subject_dn")] public string SubjectDn { get; set; } = "";
    [SugarColumn(ColumnName = "public_key_pem")] public string PublicKeyPem { get; set; } = "";
    [SugarColumn(ColumnName = "private_key_enc")] public string? PrivateKeyEnc { get; set; }
    [SugarColumn(ColumnName = "key_medium")] public short KeyMedium { get; set; } = 2;
    [SugarColumn(ColumnName = "valid_from")] public DateTimeOffset ValidFrom { get; set; }
    [SugarColumn(ColumnName = "valid_to")] public DateTimeOffset ValidTo { get; set; }
    [SugarColumn(ColumnName = "cert_status")] public short CertStatus { get; set; } = 1;
}

[SugarTable("pki.signature")]
public class PkiSignatureEntity
{
    [SugarColumn(IsPrimaryKey = true, ColumnName = "id")] public long Id { get; set; }
    [SugarColumn(ColumnName = "provider_type")] public short ProviderType { get; set; } = 1;
    [SugarColumn(ColumnName = "biz_type")] public string BizType { get; set; } = "";
    [SugarColumn(ColumnName = "biz_id")] public long BizId { get; set; }
    [SugarColumn(ColumnName = "signer_id")] public long SignerId { get; set; }
    [SugarColumn(ColumnName = "cert_serial_no")] public string CertSerialNo { get; set; } = "";
    [SugarColumn(ColumnName = "plain_sm3_hash")] public string PlainSm3Hash { get; set; } = "";
    [SugarColumn(ColumnName = "signature_b64")] public string SignatureB64 { get; set; } = "";
    [SugarColumn(ColumnName = "tsa_token_b64")] public string? TsaTokenB64 { get; set; }
    [SugarColumn(ColumnName = "signed_at")] public DateTimeOffset SignedAt { get; set; }
}

[SugarTable("audit.security_audit_log")]
public class SecurityAuditLogEntity
{
    [SugarColumn(IsPrimaryKey = true, ColumnName = "id")] public long Id { get; set; }
    [SugarColumn(ColumnName = "trace_id")] public string TraceId { get; set; } = "";
    [SugarColumn(ColumnName = "campus_id")] public long? CampusId { get; set; }
    [SugarColumn(ColumnName = "staff_id")] public long StaffId { get; set; }
    [SugarColumn(ColumnName = "dept_id")] public long? DeptId { get; set; }
    [SugarColumn(ColumnName = "terminal_id")] public string? TerminalId { get; set; }
    [SugarColumn(ColumnName = "client_ip")] public string? ClientIp { get; set; }
    [SugarColumn(ColumnName = "action_type")] public string ActionType { get; set; } = "";
    [SugarColumn(ColumnName = "target_schema")] public string? TargetSchema { get; set; }
    [SugarColumn(ColumnName = "target_table")] public string? TargetTable { get; set; }
    [SugarColumn(ColumnName = "target_id")] public long? TargetId { get; set; }
    [SugarColumn(ColumnName = "after_json", ColumnDataType = "jsonb")] public string? AfterJson { get; set; }
    [SugarColumn(ColumnName = "prev_hash")] public string PrevHash { get; set; } = "";
    [SugarColumn(ColumnName = "record_hash")] public string RecordHash { get; set; } = "";
    [SugarColumn(ColumnName = "created_at")] public DateTimeOffset CreatedAt { get; set; }
}
