using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;
using His.Contracts.Auth;
using His.Contracts.Common;
using His.Server.Core.Entities;
using His.Server.Core.Security;
using His.Server.Core.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.IdentityModel.Tokens;
using SqlSugar;

namespace His.Server.Host.Controllers;

[ApiController]
[Route("api/auth")]
public class AuthController(
    ISqlSugarClient db,
    IConfiguration config,
    PermissionService permService,
    SecurityAuditService auditService) : ControllerBase
{
    [HttpPost("login")]
    [AllowAnonymous]
    public async Task<ApiResult<LoginResponse>> Login([FromBody] LoginRequest req)
    {
        var staff = await db.Queryable<StaffEntity>()
            .FirstAsync(s => s.Username == req.Username && s.IsDeleted == 0);

        if (staff is null || !PasswordHasher.Verify(req.Password, staff.PasswordHash))
            return ApiResult<LoginResponse>.Fail("用户名或密码错误", "401");

        if (staff.IsEnabled != 1)
            return ApiResult<LoginResponse>.Fail("账号已冻结，请联系安全管理员", "403_FROZEN");

        var rawScopes = await db.Queryable<StaffScopeEntity, CampusEntity, DepartmentEntity, RoleEntity>(
                (sc, c, d, r) => new JoinQueryInfos(
                    JoinType.Inner, sc.CampusId == c.Id,
                    JoinType.Inner, sc.DeptId == d.Id,
                    JoinType.Inner, sc.RoleId == r.Id))
            .Where((sc, c, d, r) => sc.StaffId == staff.Id && c.IsEnabled == 1 && d.IsEnabled == 1 && d.IsDeleted == 0)
            .OrderBy((sc, c, d, r) => sc.IsDefault, OrderByType.Desc)
            .Select((sc, c, d, r) => new
            {
                CampusId = c.Id,
                c.CampusCode,
                c.CampusName,
                DeptId = d.Id,
                d.DeptCode,
                d.DeptName,
                d.DeptType,
                RoleId = r.Id,
                r.RoleCode,
                r.RoleName,
                sc.IsDefault
            })
            .ToListAsync();

        var scopes = rawScopes.Select(x => new StaffScopeDto(
            x.CampusId, x.CampusCode, x.CampusName,
            x.DeptId, x.DeptCode, x.DeptName, x.DeptType,
            x.RoleId, x.RoleCode, x.RoleName, x.IsDefault == 1)).ToList();

        var defaultScope = scopes.FirstOrDefault();
        var effectivePerms = await permService.GetEffectivePermissionsAsync(staff.Id, defaultScope?.DeptId);
        var token = GenerateJwt(staff);

        await auditService.WriteAsync(
            HttpContext.TraceIdentifier,
            defaultScope?.CampusId,
            staff.Id,
            defaultScope?.DeptId,
            HttpContext.Connection.RemoteIpAddress?.ToString(),
            "STAFF_LOGIN",
            "identity",
            "staff",
            staff.Id,
            new { staff.Username, defaultScope?.CampusName, defaultScope?.DeptName });

        return ApiResult<LoginResponse>.Ok(new LoginResponse(
            token, staff.Id, staff.EmpNo, staff.Username, staff.RealName, staff.TitleLevel, scopes, effectivePerms));
    }

    [HttpGet("effective-permissions")]
    [Authorize]
    public async Task<ApiResult<List<string>>> GetEffectivePermissions([FromQuery] long? deptId)
    {
        if (!long.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier), out var staffId))
            return ApiResult<List<string>>.Fail("无效登录态", "401");

        var perms = await permService.GetEffectivePermissionsAsync(staffId, deptId);
        return ApiResult<List<string>>.Ok(perms);
    }

    private string GenerateJwt(StaffEntity staff)
    {
        var key = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(
            config["Jwt:SecretKey"] ?? "DEV_ONLY_FALLBACK_KEY_REPLACE_IN_PRODUCTION_2026"));
        var creds = new SigningCredentials(key, SecurityAlgorithms.HmacSha256);

        var claims = new[]
        {
            new Claim(ClaimTypes.NameIdentifier, staff.Id.ToString()),
            new Claim(ClaimTypes.Name, staff.Username),
            new Claim("real_name", staff.RealName),
            new Claim("title_level", staff.TitleLevel.ToString())
        };

        var token = new JwtSecurityToken(
            issuer: config["Jwt:Issuer"] ?? "His.Server",
            audience: config["Jwt:Audience"] ?? "His.Client",
            claims: claims,
            expires: DateTime.UtcNow.AddHours(12),
            signingCredentials: creds);

        return new JwtSecurityTokenHandler().WriteToken(token);
    }
}
