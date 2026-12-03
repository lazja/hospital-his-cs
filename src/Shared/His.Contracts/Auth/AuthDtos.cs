namespace His.Contracts.Auth;

public record LoginRequest(string Username, string Password);

public record StaffScopeDto(
    long CampusId,
    string CampusCode,
    string CampusName,
    long DeptId,
    string DeptCode,
    string DeptName,
    short DeptType,
    long RoleId,
    string RoleCode,
    string RoleName,
    bool IsDefault);

public record LoginResponse(
    string AccessToken,
    long StaffId,
    string EmpNo,
    string Username,
    string RealName,
    short TitleLevel,
    List<StaffScopeDto> Scopes,
    List<string> EffectivePermissions);
