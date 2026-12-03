using His.Server.Core.Entities;
using SqlSugar;

namespace His.Server.Core.Services;

/// <summary>全院 RBAC + 数据域有效权限计算服务（identity Schema）</summary>
public class PermissionService(ISqlSugarClient db)
{
    public async Task<List<string>> GetEffectivePermissionsAsync(long staffId, long? deptId)
    {
        var scopeQuery = db.Queryable<StaffScopeEntity>().Where(x => x.StaffId == staffId);
        if (deptId.HasValue)
            scopeQuery = scopeQuery.Where(x => x.DeptId == deptId.Value);

        var roleIds = await scopeQuery.Select(x => x.RoleId).Distinct().ToListAsync();
        var permSet = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

        if (roleIds.Count > 0)
        {
            var rolePerms = await db.Queryable<RolePermissionEntity>()
                .Where(x => roleIds.Contains(x.RoleId))
                .Select(x => x.PermCode)
                .ToListAsync();
            foreach (var p in rolePerms) permSet.Add(p);
        }

        var overrides = await db.Queryable<StaffPermOverrideEntity>()
            .Where(x => x.StaffId == staffId)
            .ToListAsync();

        foreach (var ov in overrides)
        {
            if (ov.Effect > 0) permSet.Add(ov.PermCode);
            else if (ov.Effect < 0) permSet.Remove(ov.PermCode);
        }

        return permSet.OrderBy(x => x).ToList();
    }
}
