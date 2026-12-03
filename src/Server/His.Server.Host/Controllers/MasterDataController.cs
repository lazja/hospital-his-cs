using His.Contracts.Common;
using His.Contracts.Foundation;
using His.Contracts.MasterData;
using His.Server.Core.Entities;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SqlSugar;

namespace His.Server.Host.Controllers;

[ApiController]
[Route("api/masterdata")]
[Authorize]
public class MasterDataController(ISqlSugarClient db) : ControllerBase
{
    [HttpGet("campuses")]
    public async Task<ApiResult<List<CampusDto>>> GetCampuses()
    {
        var list = await db.Queryable<CampusEntity>()
            .Where(c => c.IsEnabled == 1 && c.IsDeleted == 0)
            .OrderByDescending(c => c.IsMain)
            .OrderBy(c => c.Id)
            .ToListAsync();

        return ApiResult<List<CampusDto>>.Ok(list.Select(c =>
            new CampusDto(c.Id, c.CampusCode, c.CampusName, c.Address, c.IsMain == 1)).ToList());
    }

    [HttpGet("departments")]
    public async Task<ApiResult<List<DepartmentDto>>> GetDepartments([FromQuery] long? campusId)
    {
        var q = db.Queryable<DepartmentEntity>().Where(d => d.IsEnabled == 1 && d.IsDeleted == 0);
        if (campusId.HasValue) q = q.Where(d => d.CampusId == campusId.Value);
        var list = await q.OrderBy(d => d.CampusId).OrderBy(d => d.Id).ToListAsync();

        return ApiResult<List<DepartmentDto>>.Ok(list.Select(d =>
            new DepartmentDto(d.Id, d.CampusId, d.DeptCode, d.DeptName, d.DeptType, d.PinyinCode)).ToList());
    }

    [HttpGet("charge-items")]
    public async Task<ApiResult<List<ChargeItemDto>>> SearchChargeItems([FromQuery] string? keyword, [FromQuery] long? sinceVersion)
    {
        var q = db.Queryable<ChargeItemEntity>().Where(x => x.IsEnabled == 1 && x.IsDeleted == 0);
        if (sinceVersion.HasValue)
            q = q.Where(x => x.DictVersion > sinceVersion.Value);

        if (!string.IsNullOrWhiteSpace(keyword))
        {
            var kw = keyword.Trim().ToUpperInvariant();
            q = q.Where(x =>
                x.ItemName.ToUpper().Contains(kw) ||
                x.ItemCode.ToUpper().Contains(kw) ||
                (x.PinyinCode != null && x.PinyinCode.ToUpper().Contains(kw)) ||
                (x.WubiCode != null && x.WubiCode.ToUpper().Contains(kw)));
        }

        var list = await q.OrderBy(x => x.Id).Take(100).ToListAsync();
        return ApiResult<List<ChargeItemDto>>.Ok(list.Select(x => new ChargeItemDto(
            x.Id, x.ItemCode, x.ItemName, x.ItemCategory, x.FeeClassCode,
            x.MedicareStdCode, x.Spec, x.Unit, x.UnitPrice, x.PinyinCode, x.DictVersion)).ToList());
    }

    [HttpGet("dict-versions")]
    public async Task<ApiResult<List<DictVersionDto>>> GetDictVersions()
    {
        var list = await db.Queryable<DictVersionEntity>().ToListAsync();
        return ApiResult<List<DictVersionDto>>.Ok(list.Select(x =>
            new DictVersionDto(x.DictName, x.CurrentVersion, x.UpdatedAt)).ToList());
    }
}
