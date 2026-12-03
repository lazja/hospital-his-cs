// ============================================================================
// 文件职责：用户密码哈希与校验工具类
// 作用说明：开发阶段采用固定盐 + SHA256 方便与 SQL 种子数据保持一致；
//          生产上线前可直接在此类内无缝替换为 BCrypt / Argon2，调用方无需修改。
// ============================================================================
using System.Security.Cryptography;
using System.Text;

namespace His.Server.Core.Security;

public static class PasswordHasher
{
    /// <summary>开发阶段密码盐值（与 deploy/init/02_seed.sql 保持一致）</summary>
    private const string DevSalt = "HIS_SALT_2026:";

    /// <summary>将明文密码加盐后计算小写十六进制 SHA256 哈希</summary>
    public static string Hash(string plainPassword)
    {
        var bytes = Encoding.UTF8.GetBytes(DevSalt + plainPassword);
        return Convert.ToHexString(SHA256.HashData(bytes)).ToLowerInvariant();
    }

    /// <summary>比对用户输入的明文密码与数据库存储的哈希是否一致</summary>
    public static bool Verify(string plainPassword, string storedHash)
        => string.Equals(Hash(plainPassword), storedHash, StringComparison.OrdinalIgnoreCase);
}
