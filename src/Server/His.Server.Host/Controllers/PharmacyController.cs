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
[Route("api/pharmacy")]
[Authorize]
public class PharmacyController(
    ISqlSugarClient db,
    SnowflakeIdGenerator idGen,
    SecurityAuditService auditService) : ControllerBase
{
    [HttpGet("prescriptions")]
    public async Task<ApiResult<List<PrescriptionDto>>> GetPharmacyPrescriptions([FromQuery] short status = 2)
    {
        var raw = await db.Queryable<OpPrescriptionEntity, PatientEntity, DepartmentEntity, StaffEntity>(
            (p, pat, d, doc) => new JoinQueryInfos(
                JoinType.Inner, p.PatientId == pat.Id,
                JoinType.Inner, p.DeptId == d.Id,
                JoinType.Inner, p.DoctorId == doc.Id))
            .Where((p, pat, d, doc) => p.Status == status)
            .OrderByDescending((p, pat, d, doc) => p.CreatedAt)
            .Take(50)
            .Select((p, pat, d, doc) => new
            {
                p.Id, p.PrescNo, p.CampusId, p.VisitId, p.PatientId,
                PatientName = pat.Name, d.DeptName, DoctorName = doc.RealName,
                p.Status, p.TotalAmount, p.SignatureId, p.CreatedAt
            }).ToListAsync();

        var ids = raw.Select(x => x.Id).ToList();
        var dtls = ids.Count > 0 ? await db.Queryable<OpPrescriptionDetailEntity>().Where(d => ids.Contains(d.PrescId)).ToListAsync() : [];
        var dtlMap = dtls.GroupBy(d => d.PrescId).ToDictionary(g => g.Key, g => g.Select(d =>
            new PrescriptionDetailDto(d.Id, d.ChargeItemId, d.DrugId, d.ItemName, d.Spec, d.Quantity, d.Unit, d.UnitPrice, d.Amount)).ToList());

        return ApiResult<List<PrescriptionDto>>.Ok(raw.Select(x => new PrescriptionDto(
            x.Id, x.PrescNo, x.CampusId, x.VisitId, x.PatientId, x.PatientName, x.DeptName, x.DoctorName,
            x.Status, x.TotalAmount, x.SignatureId, x.CreatedAt, dtlMap.GetValueOrDefault(x.Id, []))).ToList());
    }

    [HttpGet("stock-batches")]
    public async Task<ApiResult<List<StockBatchDto>>> GetStockBatches()
    {
        var raw = await db.Queryable<PhaStockBatchEntity, DepartmentEntity, DrugEntity>(
            (b, w, d) => new JoinQueryInfos(
                JoinType.Inner, b.WarehouseId == w.Id,
                JoinType.Inner, b.DrugId == d.Id))
            .OrderBy((b, w, d) => b.ExpireDate)
            .Select((b, w, d) => new
            {
                b.Id, b.CampusId, WarehouseName = w.DeptName, DrugName = d.GenericName,
                b.BatchNo, b.ExpireDate, b.QtyAvailable, b.QtyFrozen
            }).ToListAsync();

        return ApiResult<List<StockBatchDto>>.Ok(raw.Select(x => new StockBatchDto(
            x.Id, x.CampusId, x.WarehouseName, x.DrugName, x.BatchNo, x.ExpireDate, x.QtyAvailable, x.QtyFrozen)).ToList());
    }

    /// <summary>FEFO 近效期先出核对发药（原子乐观锁防超卖 + 写只增库存流水）</summary>
    [HttpPost("dispense/{prescId:long}")]
    public async Task<ApiResult<string>> Dispense(long prescId)
    {
        var staffId = long.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);
        var presc = await db.Queryable<OpPrescriptionEntity>().FirstAsync(p => p.Id == prescId);
        if (presc is null || presc.Status != 2) return ApiResult<string>.Fail("处方不存在或非待发药状态", "400");

        var dtls = await db.Queryable<OpPrescriptionDetailEntity>().Where(d => d.PrescId == prescId).ToListAsync();
        var warehouseId = presc.CampusId == 102 ? 2003L : 1004L;
        var deductedLog = new List<string>();

        foreach (var d in dtls.Where(x => x.DrugId.HasValue))
        {
            var remain = d.Quantity;
            var batches = await db.Queryable<PhaStockBatchEntity>()
                .Where(b => b.WarehouseId == warehouseId && b.DrugId == d.DrugId!.Value && b.QtyAvailable > 0)
                .OrderBy(b => b.ExpireDate) // FEFO 近效期先出
                .ToListAsync();

            foreach (var b in batches)
            {
                if (remain <= 0) break;
                var take = Math.Min(b.QtyAvailable, remain);
                var ok = await db.Ado.ExecuteCommandAsync(
                    "UPDATE pharmacy.stock_batch SET qty_available = qty_available - @take, row_version = row_version + 1 WHERE id = @id AND qty_available >= @take AND row_version = @ver",
                    new { take, id = b.Id, ver = b.RowVersion });
                if (ok == 0) return ApiResult<string>.Fail($"药品【{d.ItemName}】并发扣库存冲突，请重试", "409");

                await db.Insertable(new PhaStockLedgerEntity
                {
                    Id = idGen.NextId(), CampusId = presc.CampusId, WarehouseId = warehouseId, DrugId = b.DrugId,
                    BatchId = b.Id, BizType = 6, BizOrderId = prescId, ChangeQty = -take,
                    AfterQty = b.QtyAvailable - take, OperatorId = staffId, CreatedAt = DateTimeOffset.UtcNow
                }).ExecuteCommandAsync();

                deductedLog.Add($"{d.ItemName}[批号{b.BatchNo}效期{b.ExpireDate:yyyy-MM}]×{take:0.##}");
                remain -= take;
            }
            if (remain > 0) return ApiResult<string>.Fail($"药品【{d.ItemName}】药房可用库存不足", "400");
        }

        presc.Status = 3; // 已发药
        await db.Updateable(presc).UpdateColumns(p => new { p.Status }).ExecuteCommandAsync();

        await auditService.WriteAsync(HttpContext.TraceIdentifier, presc.CampusId, staffId, warehouseId,
            HttpContext.Connection.RemoteIpAddress?.ToString(), "PHA_DISPENSE_FEFO", "pharmacy", "stock_ledger", prescId,
            new { presc.PrescNo, deducted = deductedLog });

        return ApiResult<string>.Ok($"FEFO 发药成功：{string.Join("，", deductedLog)}");
    }

    [HttpPost("return/{prescId:long}")]
    public async Task<ApiResult<string>> ReturnDrugs(long prescId)
    {
        var staffId = long.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);
        var presc = await db.Queryable<OpPrescriptionEntity>().FirstAsync(p => p.Id == prescId);
        if (presc is null || presc.Status != 3) return ApiResult<string>.Fail("仅已发药处方可执行退药入库", "400");

        var ledgers = await db.Queryable<PhaStockLedgerEntity>()
            .Where(l => l.BizOrderId == prescId && l.BizType == 6).ToListAsync();

        foreach (var l in ledgers)
        {
            var retQty = Math.Abs(l.ChangeQty);
            await db.Ado.ExecuteCommandAsync(
                "UPDATE pharmacy.stock_batch SET qty_available = qty_available + @qty, row_version = row_version + 1 WHERE id = @id",
                new { qty = retQty, id = l.BatchId });
            var batch = await db.Queryable<PhaStockBatchEntity>().FirstAsync(b => b.Id == l.BatchId);
            await db.Insertable(new PhaStockLedgerEntity
            {
                Id = idGen.NextId(), CampusId = presc.CampusId, WarehouseId = l.WarehouseId, DrugId = l.DrugId,
                BatchId = l.BatchId, BizType = 7, BizOrderId = prescId, ChangeQty = retQty,
                AfterQty = batch?.QtyAvailable ?? retQty, OperatorId = staffId, CreatedAt = DateTimeOffset.UtcNow
            }).ExecuteCommandAsync();
        }

        presc.Status = 4; // 已退药待退费
        await db.Updateable(presc).UpdateColumns(p => new { p.Status }).ExecuteCommandAsync();
        return ApiResult<string>.Ok("退药入库成功，收费处现在可执行退费红冲");
    }
}
