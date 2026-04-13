using System.Security.Cryptography;
using Microsoft.IdentityModel.Tokens;

namespace SabLikh.Infrastructure.Auth;

public sealed class JwtKeyMaterial
{
    public JwtKeyMaterial(JwtOptions options)
    {
        if (!string.IsNullOrWhiteSpace(options.PrivateKeyPem) && !string.IsNullOrWhiteSpace(options.PublicKeyPem))
        {
            var privateRsa = RSA.Create();
            privateRsa.ImportFromPem(options.PrivateKeyPem);

            var publicRsa = RSA.Create();
            publicRsa.ImportFromPem(options.PublicKeyPem);

            PrivateRsa = privateRsa;
            PublicRsa = publicRsa;
        }
        else
        {
            PrivateRsa = RSA.Create(2048);
            PublicRsa = RSA.Create();
            PublicRsa.ImportParameters(PrivateRsa.ExportParameters(false));
        }

        var publicParameters = PublicRsa.ExportParameters(false);
        var keyIdBytes = SHA256.HashData(publicParameters.Modulus ?? []);
        KeyId = Base64UrlEncoder.Encode(keyIdBytes);

        PrivateKey = new RsaSecurityKey(PrivateRsa) { KeyId = KeyId };
        PublicKey = new RsaSecurityKey(PublicRsa) { KeyId = KeyId };
    }

    public RSA PrivateRsa { get; }
    public RSA PublicRsa { get; }
    public string KeyId { get; }
    public SecurityKey PrivateKey { get; }
    public SecurityKey PublicKey { get; }
}
