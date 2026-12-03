using System.Text;
using Org.BouncyCastle.Asn1.GM;
using Org.BouncyCastle.Crypto;
using Org.BouncyCastle.Crypto.Digests;
using Org.BouncyCastle.Crypto.Generators;
using Org.BouncyCastle.Crypto.Parameters;
using Org.BouncyCastle.Crypto.Signers;
using Org.BouncyCastle.Math;
using Org.BouncyCastle.Security;

namespace His.Server.Core.BuildingBlocks;

/// <summary>国密 SM2 签名验签与 SM3 哈希工具（基于 BouncyCastle，满足密评与自建 PKI 要求）</summary>
public static class SmCryptoHelper
{
    private static readonly ECDomainParameters Sm2Domain = BuildDomain();

    private static ECDomainParameters BuildDomain()
    {
        var x9 = GMNamedCurves.GetByName("sm2p256v1");
        return new ECDomainParameters(x9.Curve, x9.G, x9.N, x9.H);
    }

    public static string Sm3Hex(string input)
    {
        var data = Encoding.UTF8.GetBytes(input);
        var digest = new SM3Digest();
        digest.BlockUpdate(data, 0, data.Length);
        var output = new byte[digest.GetDigestSize()];
        digest.DoFinal(output, 0);
        return Convert.ToHexString(output).ToLowerInvariant();
    }

    public static (string PublicKeyHex, string PrivateKeyHex) GenerateSm2KeyPair()
    {
        var gen = new ECKeyPairGenerator();
        gen.Init(new ECKeyGenerationParameters(Sm2Domain, new SecureRandom()));
        AsymmetricCipherKeyPair pair = gen.GenerateKeyPair();
        var pub = (ECPublicKeyParameters)pair.Public;
        var priv = (ECPrivateKeyParameters)pair.Private;
        return (
            Convert.ToHexString(pub.Q.GetEncoded(false)).ToLowerInvariant(),
            priv.D.ToString(16).PadLeft(64, '0'));
    }

    public static string SignSm2(string plainText, string privateKeyHex)
    {
        var d = new BigInteger(privateKeyHex, 16);
        var privParams = new ECPrivateKeyParameters(d, Sm2Domain);
        var signer = new SM2Signer();
        signer.Init(true, new ParametersWithRandom(privParams, new SecureRandom()));
        var bytes = Encoding.UTF8.GetBytes(plainText);
        signer.BlockUpdate(bytes, 0, bytes.Length);
        return Convert.ToBase64String(signer.GenerateSignature());
    }

    public static bool VerifySm2(string plainText, string signatureB64, string publicKeyHex)
    {
        try
        {
            var q = Sm2Domain.Curve.DecodePoint(Convert.FromHexString(publicKeyHex));
            var pubParams = new ECPublicKeyParameters(q, Sm2Domain);
            var signer = new SM2Signer();
            signer.Init(false, pubParams);
            var bytes = Encoding.UTF8.GetBytes(plainText);
            signer.BlockUpdate(bytes, 0, bytes.Length);
            return signer.VerifySignature(Convert.FromBase64String(signatureB64));
        }
        catch
        {
            return false;
        }
    }
}
