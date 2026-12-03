using His.Contracts.Outpatient;
using His.Server.Core.BuildingBlocks;
using His.Server.Core.Entities;
using SqlSugar;

namespace His.Server.Core.Services;

/// <summary>自研合理用药审查引擎（过敏冲突禁止级 / ATC 重复用药警示级 / 极量校验）</summary>
public class RxReviewService(ISqlSugarClient db, SnowflakeIdGenerator idGen)
{
    public async Task<RxReviewResult> ReviewPrescriptionAsync(
        long campusId, long patientId, long visitId, long doctorId, List<PrescDetailInput> items)
    {
        var hits = new List<RxReviewItemHit>();
        var chargeItemIds = items.Select(x => x.ChargeItemId).Distinct().ToList();
        var drugs = await db.Queryable<DrugEntity>().Where(d => chargeItemIds.Contains(d.ChargeItemId)).ToListAsync();
        var drugMap = drugs.ToDictionary(d => d.ChargeItemId);

        var drugIds = drugs.Select(d => d.Id).ToList();
        var knowledges = drugIds.Count > 0
            ? await db.Queryable<DrugKnowledgeEntity>().Where(k => drugIds.Contains(k.DrugId)).ToListAsync()
            : [];
        var knowMap = knowledges.ToDictionary(k => k.DrugId);

        var allergies = await db.Queryable<PatientAllergyEntity>()
            .Where(a => a.PatientId == patientId && a.IsActive == 1)
            .ToListAsync();

        var seenAtc = new Dictionary<string, string>();

        foreach (var item in items)
        {
            if (!drugMap.TryGetValue(item.ChargeItemId, out var drug)) continue;
            if (!knowMap.TryGetValue(drug.Id, out var know)) continue;

            // 规则 1：过敏史 / 交叉过敏组冲突（仅已药师复核发布 review_status=2 才可启用禁止级 3）
            if (!string.IsNullOrWhiteSpace(know.AllergyGroupCode))
            {
                var matchedAllergy = allergies.FirstOrDefault(a =>
                    string.Equals(a.AllergenCode, know.AllergyGroupCode, StringComparison.OrdinalIgnoreCase));
                if (matchedAllergy is not null)
                {
                    short level = know.ReviewStatus == 2 ? (short)3 : (short)1;
                    hits.Add(new RxReviewItemHit(
                        level,
                        "过敏史冲突拦截",
                        drug.GenericName,
                        $"患者登记有【{matchedAllergy.AllergenName}】过敏（严重度 {matchedAllergy.Severity} 级），交叉过敏组 {know.AllergyGroupCode} 严禁开立！",
                        know.SourceRef));
                }
            }

            // 规则 2：同 ATC 药理类重复用药（警示级 2）
            var atc5 = know.AtcCode.Length >= 5 ? know.AtcCode[..5] : know.AtcCode;
            if (seenAtc.TryGetValue(atc5, out var prevDrug))
            {
                hits.Add(new RxReviewItemHit(
                    2,
                    "重复用药警示",
                    drug.GenericName,
                    $"与本张处方中【{prevDrug}】同属 ATC 药理类（{atc5}），请核查是否重复开药。",
                    know.SourceRef));
            }
            else
            {
                seenAtc[atc5] = drug.GenericName;
            }

            // 规则 3：单次开药极量校验（警示级 2）
            if (know.MaxSingleQty.HasValue && item.Quantity > know.MaxSingleQty.Value)
            {
                hits.Add(new RxReviewItemHit(
                    2,
                    "超单次开药极量",
                    drug.GenericName,
                    $"开立数量 {item.Quantity:0.##}{drug.Unit} 超过常规上限 {know.MaxSingleQty.Value:0.##}{drug.Unit}，请核对用量。",
                    know.SourceRef));
            }
        }

        short maxLevel = hits.Count == 0 ? (short)0 : hits.Max(h => h.Level);
        bool passed = maxLevel < 3;

        await db.Insertable(new RxReviewLogEntity
        {
            Id = idGen.NextId(),
            CampusId = campusId,
            PatientId = patientId,
            VisitId = visitId,
            DoctorId = doctorId,
            MaxLevel = maxLevel,
            SummaryMsg = hits.Count == 0 ? "审方通过" : string.Join("；", hits.Select(h => $"{h.RuleName}:{h.DrugName}")),
            CreatedAt = DateTimeOffset.UtcNow
        }).ExecuteCommandAsync();

        return new RxReviewResult(passed, maxLevel, hits);
    }
}
