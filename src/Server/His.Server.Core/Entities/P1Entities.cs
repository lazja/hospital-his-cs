using SqlSugar;

namespace His.Server.Core.Entities;

[SugarTable("patient.patient")]
public class PatientEntity
{
    [SugarColumn(IsPrimaryKey = true, ColumnName = "id")] public long Id { get; set; }
    [SugarColumn(ColumnName = "patient_no")] public string PatientNo { get; set; } = "";
    [SugarColumn(ColumnName = "name")] public string Name { get; set; } = "";
    [SugarColumn(ColumnName = "pinyin_code")] public string? PinyinCode { get; set; }
    [SugarColumn(ColumnName = "gender")] public short Gender { get; set; } = 1;
    [SugarColumn(ColumnName = "birth_date")] public DateTime BirthDate { get; set; } = new(1985, 1, 1);
    [SugarColumn(ColumnName = "phone_mask")] public string? PhoneMask { get; set; }
    [SugarColumn(ColumnName = "fee_type")] public short FeeType { get; set; } = 1;
    [SugarColumn(ColumnName = "allergy_summary")] public string? AllergySummary { get; set; }
    [SugarColumn(ColumnName = "is_deleted")] public short IsDeleted { get; set; }
}

[SugarTable("patient.patient_allergy")]
public class PatientAllergyEntity
{
    [SugarColumn(IsPrimaryKey = true, ColumnName = "id")] public long Id { get; set; }
    [SugarColumn(ColumnName = "patient_id")] public long PatientId { get; set; }
    [SugarColumn(ColumnName = "allergen_type")] public short AllergenType { get; set; } = 1;
    [SugarColumn(ColumnName = "allergen_code")] public string AllergenCode { get; set; } = "";
    [SugarColumn(ColumnName = "allergen_name")] public string AllergenName { get; set; } = "";
    [SugarColumn(ColumnName = "severity")] public short Severity { get; set; } = 2;
    [SugarColumn(ColumnName = "reaction_desc")] public string? ReactionDesc { get; set; }
    [SugarColumn(ColumnName = "is_active")] public short IsActive { get; set; } = 1;
}

[SugarTable("outpatient.schedule")]
public class OpScheduleEntity
{
    [SugarColumn(IsPrimaryKey = true, ColumnName = "id")] public long Id { get; set; }
    [SugarColumn(ColumnName = "campus_id")] public long CampusId { get; set; }
    [SugarColumn(ColumnName = "schedule_date")] public DateTime ScheduleDate { get; set; }
    [SugarColumn(ColumnName = "time_slot")] public short TimeSlot { get; set; }
    [SugarColumn(ColumnName = "dept_id")] public long DeptId { get; set; }
    [SugarColumn(ColumnName = "doctor_id")] public long DoctorId { get; set; }
    [SugarColumn(ColumnName = "reg_type")] public short RegType { get; set; }
    [SugarColumn(ColumnName = "charge_item_id")] public long ChargeItemId { get; set; }
    [SugarColumn(ColumnName = "total_quota")] public int TotalQuota { get; set; }
    [SugarColumn(ColumnName = "used_quota")] public int UsedQuota { get; set; }
    [SugarColumn(ColumnName = "status")] public short Status { get; set; } = 1;
    [SugarColumn(ColumnName = "row_version")] public int RowVersion { get; set; } = 1;
}

[SugarTable("outpatient.visit")]
public class OpVisitEntity
{
    [SugarColumn(IsPrimaryKey = true, ColumnName = "id")] public long Id { get; set; }
    [SugarColumn(ColumnName = "visit_no")] public string VisitNo { get; set; } = "";
    [SugarColumn(ColumnName = "campus_id")] public long CampusId { get; set; }
    [SugarColumn(ColumnName = "patient_id")] public long PatientId { get; set; }
    [SugarColumn(ColumnName = "schedule_id")] public long ScheduleId { get; set; }
    [SugarColumn(ColumnName = "dept_id")] public long DeptId { get; set; }
    [SugarColumn(ColumnName = "doctor_id")] public long DoctorId { get; set; }
    [SugarColumn(ColumnName = "queue_no")] public int QueueNo { get; set; }
    [SugarColumn(ColumnName = "fee_type")] public short FeeType { get; set; } = 1;
    [SugarColumn(ColumnName = "visit_status")] public short VisitStatus { get; set; }
    [SugarColumn(ColumnName = "reg_time")] public DateTimeOffset RegTime { get; set; }
    [SugarColumn(ColumnName = "chief_complaint")] public string? ChiefComplaint { get; set; }
    [SugarColumn(ColumnName = "main_diag_name")] public string? MainDiagName { get; set; }
}

[SugarTable("outpatient.diagnosis")]
public class OpDiagnosisEntity
{
    [SugarColumn(IsPrimaryKey = true, ColumnName = "id")] public long Id { get; set; }
    [SugarColumn(ColumnName = "visit_id")] public long VisitId { get; set; }
    [SugarColumn(ColumnName = "icd_code")] public string IcdCode { get; set; } = "";
    [SugarColumn(ColumnName = "diag_name")] public string DiagName { get; set; } = "";
    [SugarColumn(ColumnName = "is_main")] public short IsMain { get; set; } = 1;
}

[SugarTable("outpatient.prescription")]
public class OpPrescriptionEntity
{
    [SugarColumn(IsPrimaryKey = true, ColumnName = "id")] public long Id { get; set; }
    [SugarColumn(ColumnName = "presc_no")] public string PrescNo { get; set; } = "";
    [SugarColumn(ColumnName = "campus_id")] public long CampusId { get; set; }
    [SugarColumn(ColumnName = "visit_id")] public long VisitId { get; set; }
    [SugarColumn(ColumnName = "patient_id")] public long PatientId { get; set; }
    [SugarColumn(ColumnName = "dept_id")] public long DeptId { get; set; }
    [SugarColumn(ColumnName = "doctor_id")] public long DoctorId { get; set; }
    [SugarColumn(ColumnName = "rx_review_status")] public short RxReviewStatus { get; set; } = 1;
    [SugarColumn(ColumnName = "status")] public short Status { get; set; } = 1;
    [SugarColumn(ColumnName = "total_amount")] public decimal TotalAmount { get; set; }
    [SugarColumn(ColumnName = "signature_id")] public long? SignatureId { get; set; }
    [SugarColumn(ColumnName = "created_at")] public DateTimeOffset CreatedAt { get; set; }
}

[SugarTable("outpatient.prescription_detail")]
public class OpPrescriptionDetailEntity
{
    [SugarColumn(IsPrimaryKey = true, ColumnName = "id")] public long Id { get; set; }
    [SugarColumn(ColumnName = "presc_id")] public long PrescId { get; set; }
    [SugarColumn(ColumnName = "charge_item_id")] public long ChargeItemId { get; set; }
    [SugarColumn(ColumnName = "drug_id")] public long? DrugId { get; set; }
    [SugarColumn(ColumnName = "item_name")] public string ItemName { get; set; } = "";
    [SugarColumn(ColumnName = "spec")] public string? Spec { get; set; }
    [SugarColumn(ColumnName = "dosage")] public string? Dosage { get; set; }
    [SugarColumn(ColumnName = "usage_freq")] public string? UsageFreq { get; set; }
    [SugarColumn(ColumnName = "quantity")] public decimal Quantity { get; set; }
    [SugarColumn(ColumnName = "unit")] public string Unit { get; set; } = "";
    [SugarColumn(ColumnName = "unit_price")] public decimal UnitPrice { get; set; }
    [SugarColumn(ColumnName = "amount")] public decimal Amount { get; set; }
    [SugarColumn(ColumnName = "exec_dept_id")] public long? ExecDeptId { get; set; }
}

[SugarTable("rx_review.drug_knowledge")]
public class DrugKnowledgeEntity
{
    [SugarColumn(IsPrimaryKey = true, ColumnName = "id")] public long Id { get; set; }
    [SugarColumn(ColumnName = "drug_id")] public long DrugId { get; set; }
    [SugarColumn(ColumnName = "atc_code")] public string AtcCode { get; set; } = "";
    [SugarColumn(ColumnName = "ingredient_name")] public string IngredientName { get; set; } = "";
    [SugarColumn(ColumnName = "allergy_group_code")] public string? AllergyGroupCode { get; set; }
    [SugarColumn(ColumnName = "max_single_qty")] public decimal? MaxSingleQty { get; set; }
    [SugarColumn(ColumnName = "source_ref")] public string SourceRef { get; set; } = "";
    [SugarColumn(ColumnName = "review_status")] public short ReviewStatus { get; set; } = 2;
}

[SugarTable("rx_review.review_log")]
public class RxReviewLogEntity
{
    [SugarColumn(IsPrimaryKey = true, ColumnName = "id")] public long Id { get; set; }
    [SugarColumn(ColumnName = "campus_id")] public long CampusId { get; set; }
    [SugarColumn(ColumnName = "patient_id")] public long PatientId { get; set; }
    [SugarColumn(ColumnName = "visit_id")] public long VisitId { get; set; }
    [SugarColumn(ColumnName = "doctor_id")] public long DoctorId { get; set; }
    [SugarColumn(ColumnName = "max_level")] public short MaxLevel { get; set; }
    [SugarColumn(ColumnName = "summary_msg")] public string SummaryMsg { get; set; } = "";
    [SugarColumn(ColumnName = "created_at")] public DateTimeOffset CreatedAt { get; set; }
}

[SugarTable("pharmacy.drug")]
public class DrugEntity
{
    [SugarColumn(IsPrimaryKey = true, ColumnName = "id")] public long Id { get; set; }
    [SugarColumn(ColumnName = "charge_item_id")] public long ChargeItemId { get; set; }
    [SugarColumn(ColumnName = "drug_code")] public string DrugCode { get; set; } = "";
    [SugarColumn(ColumnName = "generic_name")] public string GenericName { get; set; } = "";
    [SugarColumn(ColumnName = "spec")] public string Spec { get; set; } = "";
    [SugarColumn(ColumnName = "unit")] public string Unit { get; set; } = "";
}

[SugarTable("pharmacy.stock_batch")]
public class PhaStockBatchEntity
{
    [SugarColumn(IsPrimaryKey = true, ColumnName = "id")] public long Id { get; set; }
    [SugarColumn(ColumnName = "campus_id")] public long CampusId { get; set; }
    [SugarColumn(ColumnName = "warehouse_id")] public long WarehouseId { get; set; }
    [SugarColumn(ColumnName = "drug_id")] public long DrugId { get; set; }
    [SugarColumn(ColumnName = "batch_no")] public string BatchNo { get; set; } = "";
    [SugarColumn(ColumnName = "expire_date")] public DateTime ExpireDate { get; set; }
    [SugarColumn(ColumnName = "retail_price")] public decimal RetailPrice { get; set; }
    [SugarColumn(ColumnName = "qty_available")] public decimal QtyAvailable { get; set; }
    [SugarColumn(ColumnName = "qty_frozen")] public decimal QtyFrozen { get; set; }
    [SugarColumn(ColumnName = "row_version")] public int RowVersion { get; set; } = 1;
}

[SugarTable("pharmacy.stock_ledger")]
public class PhaStockLedgerEntity
{
    [SugarColumn(IsPrimaryKey = true, ColumnName = "id")] public long Id { get; set; }
    [SugarColumn(ColumnName = "campus_id")] public long CampusId { get; set; }
    [SugarColumn(ColumnName = "warehouse_id")] public long WarehouseId { get; set; }
    [SugarColumn(ColumnName = "drug_id")] public long DrugId { get; set; }
    [SugarColumn(ColumnName = "batch_id")] public long BatchId { get; set; }
    [SugarColumn(ColumnName = "biz_type")] public short BizType { get; set; }
    [SugarColumn(ColumnName = "biz_order_id")] public long BizOrderId { get; set; }
    [SugarColumn(ColumnName = "change_qty")] public decimal ChangeQty { get; set; }
    [SugarColumn(ColumnName = "after_qty")] public decimal AfterQty { get; set; }
    [SugarColumn(ColumnName = "operator_id")] public long OperatorId { get; set; }
    [SugarColumn(ColumnName = "created_at")] public DateTimeOffset CreatedAt { get; set; }
}

[SugarTable("billing.charge_detail")]
public class ChargeDetailEntity
{
    [SugarColumn(IsPrimaryKey = true, ColumnName = "id")] public long Id { get; set; }
    [SugarColumn(ColumnName = "campus_id")] public long CampusId { get; set; }
    [SugarColumn(ColumnName = "patient_id")] public long PatientId { get; set; }
    [SugarColumn(ColumnName = "visit_type")] public short VisitType { get; set; } = 1;
    [SugarColumn(ColumnName = "visit_id")] public long VisitId { get; set; }
    [SugarColumn(ColumnName = "source_type")] public short SourceType { get; set; }
    [SugarColumn(ColumnName = "source_id")] public long SourceId { get; set; }
    [SugarColumn(ColumnName = "charge_item_id")] public long ChargeItemId { get; set; }
    [SugarColumn(ColumnName = "item_name")] public string ItemName { get; set; } = "";
    [SugarColumn(ColumnName = "fee_class_code")] public string FeeClassCode { get; set; } = "";
    [SugarColumn(ColumnName = "unit_price")] public decimal UnitPrice { get; set; }
    [SugarColumn(ColumnName = "quantity")] public decimal Quantity { get; set; }
    [SugarColumn(ColumnName = "total_amount")] public decimal TotalAmount { get; set; }
    [SugarColumn(ColumnName = "order_dept_id")] public long OrderDeptId { get; set; }
    [SugarColumn(ColumnName = "exec_dept_id")] public long ExecDeptId { get; set; }
    [SugarColumn(ColumnName = "refund_origin_id")] public long? RefundOriginId { get; set; }
    [SugarColumn(ColumnName = "settlement_id")] public long? SettlementId { get; set; }
    [SugarColumn(ColumnName = "charge_time")] public DateTimeOffset ChargeTime { get; set; }
    [SugarColumn(ColumnName = "operator_id")] public long OperatorId { get; set; }
}

[SugarTable("billing.settlement")]
public class SettlementEntity
{
    [SugarColumn(IsPrimaryKey = true, ColumnName = "id")] public long Id { get; set; }
    [SugarColumn(ColumnName = "settle_no")] public string SettleNo { get; set; } = "";
    [SugarColumn(ColumnName = "campus_id")] public long CampusId { get; set; }
    [SugarColumn(ColumnName = "patient_id")] public long PatientId { get; set; }
    [SugarColumn(ColumnName = "patient_name")] public string PatientName { get; set; } = "";
    [SugarColumn(ColumnName = "visit_type")] public short VisitType { get; set; } = 1;
    [SugarColumn(ColumnName = "visit_id")] public long VisitId { get; set; }
    [SugarColumn(ColumnName = "presc_id")] public long? PrescId { get; set; }
    [SugarColumn(ColumnName = "total_amount")] public decimal TotalAmount { get; set; }
    [SugarColumn(ColumnName = "self_pay_amount")] public decimal SelfPayAmount { get; set; }
    [SugarColumn(ColumnName = "pay_channel")] public short PayChannel { get; set; } = 2;
    [SugarColumn(ColumnName = "is_refund")] public short IsRefund { get; set; }
    [SugarColumn(ColumnName = "refund_origin_id")] public long? RefundOriginId { get; set; }
    [SugarColumn(ColumnName = "daily_close_id")] public long? DailyCloseId { get; set; }
    [SugarColumn(ColumnName = "cashier_id")] public long CashierId { get; set; }
    [SugarColumn(ColumnName = "settle_time")] public DateTimeOffset SettleTime { get; set; }
}

[SugarTable("billing.daily_close")]
public class DailyCloseEntity
{
    [SugarColumn(IsPrimaryKey = true, ColumnName = "id")] public long Id { get; set; }
    [SugarColumn(ColumnName = "close_no")] public string CloseNo { get; set; } = "";
    [SugarColumn(ColumnName = "campus_id")] public long CampusId { get; set; }
    [SugarColumn(ColumnName = "cashier_id")] public long CashierId { get; set; }
    [SugarColumn(ColumnName = "total_income")] public decimal TotalIncome { get; set; }
    [SugarColumn(ColumnName = "total_refund")] public decimal TotalRefund { get; set; }
    [SugarColumn(ColumnName = "net_amount")] public decimal NetAmount { get; set; }
    [SugarColumn(ColumnName = "settle_count")] public int SettleCount { get; set; }
    [SugarColumn(ColumnName = "created_at")] public DateTimeOffset CreatedAt { get; set; }
}
