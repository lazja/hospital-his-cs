using His.Contracts.Foundation;
using His.Server.Core.BuildingBlocks;
using His.Server.Core.Entities;
using SqlSugar;

namespace His.Server.Core.Services;

/// <summary>自建 SM2-PKI 电子签名服务（业务层仅依赖此契约，未来可平滑切换持牌 CA）</summary>
public interface ISignatureService
{
    Task<PkiSignResponse> SignAsync(long staffId, string staffName, PkiSignRequest req);
    Task<PkiVerifyResponse> VerifyAsync(long signatureId, string plainContent);
}

public class PkiSignatureService(ISqlSugarClient db, SnowflakeIdGenerator idGen) : ISignatureService
{
    public async Task<PkiSignResponse> SignAsync(long staffId, string staffName, PkiSignRequest req)
    {
        var cert = await db.Queryable<PkiCertificateEntity>()
            .Where(c => c.StaffId == staffId && c.CertStatus == 1)
            .OrderByDescending(c => c.Id)
            .FirstAsync();

        if (cert is null)
        {
            var (pubHex, privHex) = SmCryptoHelper.GenerateSm2KeyPair();
            var now = DateTimeOffset.UtcNow;
            cert = new PkiCertificateEntity
            {
                Id = idGen.NextId(),
                StaffId = staffId,
                SerialNo = $"CX-SM2-{staffId}-{now:yyyyMMddHHmmss}",
                SubjectDn = $"CN={staffName},O=澄心市第一人民医院,C=CN",
                PublicKeyPem = pubHex,
                PrivateKeyEnc = privHex,
                KeyMedium = 2,
                ValidFrom = now,
                ValidTo = now.AddYears(2),
                CertStatus = 1
            };
            await db.Insertable(cert).ExecuteCommandAsync();
        }

        var sm3Hash = SmCryptoHelper.Sm3Hex(req.PlainContent);
        var sigB64 = SmCryptoHelper.SignSm2(req.PlainContent, cert.PrivateKeyEnc!);
        var signedAt = DateTimeOffset.UtcNow;
        var sigEntity = new PkiSignatureEntity
        {
            Id = idGen.NextId(),
            ProviderType = 1,
            BizType = req.BizType,
            BizId = req.BizId,
            SignerId = staffId,
            CertSerialNo = cert.SerialNo,
            PlainSm3Hash = sm3Hash,
            SignatureB64 = sigB64,
            SignedAt = signedAt
        };
        await db.Insertable(sigEntity).ExecuteCommandAsync();

        return new PkiSignResponse(sigEntity.Id, cert.SerialNo, sm3Hash, sigB64, signedAt);
    }

    public async Task<PkiVerifyResponse> VerifyAsync(long signatureId, string plainContent)
    {
        var sig = await db.Queryable<PkiSignatureEntity>().FirstAsync(s => s.Id == signatureId);
        if (sig is null)
            return new PkiVerifyResponse(signatureId, false, "", "", DateTimeOffset.MinValue, "签名存证不存在");

        var cert = await db.Queryable<PkiCertificateEntity>().FirstAsync(c => c.SerialNo == sig.CertSerialNo);
        if (cert is null)
            return new PkiVerifyResponse(signatureId, false, sig.CertSerialNo, sig.PlainSm3Hash, sig.SignedAt, "签名证书不存在");

        var currentHash = SmCryptoHelper.Sm3Hex(plainContent);
        var hashMatch = string.Equals(currentHash, sig.PlainSm3Hash, StringComparison.OrdinalIgnoreCase);
        var sm2Valid = hashMatch && SmCryptoHelper.VerifySm2(plainContent, sig.SignatureB64, cert.PublicKeyPem);

        return new PkiVerifyResponse(
            sig.Id,
            sm2Valid,
            sig.CertSerialNo,
            sig.PlainSm3Hash,
            sig.SignedAt,
            sm2Valid ? "SM2 签名与 SM3 摘要验签通过（文档未被篡改）" : "验签失败：原文已被修改或签名无效");
    }
}
