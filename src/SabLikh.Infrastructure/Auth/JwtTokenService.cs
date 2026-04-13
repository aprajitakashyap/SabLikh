using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Security.Cryptography;
using System.Text;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.Tokens;
using SabLikh.Application.Abstractions.Security;
using SabLikh.Application.Contracts;
using SabLikh.Domain.Entities;

namespace SabLikh.Infrastructure.Auth;

public sealed class JwtTokenService(
    IOptions<JwtOptions> optionsAccessor,
    JwtKeyMaterial keyMaterial,
    TimeProvider timeProvider) : ITokenService
{
    private readonly JwtOptions _options = optionsAccessor.Value;

    public AccessTokenResponse CreateAccessToken(User user)
    {
        var now = timeProvider.GetUtcNow();
        var expiresAt = now.AddMinutes(_options.AccessTokenMinutes);
        var signingCredentials = new SigningCredentials(keyMaterial.PrivateKey, SecurityAlgorithms.RsaSha256);

        var token = new JwtSecurityToken(
            issuer: _options.Issuer,
            audience: _options.Audience,
            claims:
            [
                new Claim(JwtRegisteredClaimNames.Sub, user.Id.ToString()),
                new Claim(JwtRegisteredClaimNames.Email, user.Email),
                new Claim(JwtRegisteredClaimNames.Jti, Guid.NewGuid().ToString())
            ],
            notBefore: now.UtcDateTime,
            expires: expiresAt.UtcDateTime,
            signingCredentials: signingCredentials);

        token.Header["kid"] = keyMaterial.KeyId;

        return new AccessTokenResponse(
            new JwtSecurityTokenHandler().WriteToken(token),
            (int)TimeSpan.FromMinutes(_options.AccessTokenMinutes).TotalSeconds,
            new UserSummaryResponse(user.Id, user.Email));
    }

    public (string RawToken, string TokenHash, DateTimeOffset ExpiresAt) CreateRefreshToken()
    {
        var tokenBytes = RandomNumberGenerator.GetBytes(64);
        var rawToken = Base64UrlEncoder.Encode(tokenBytes);
        var hashedToken = Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(rawToken))).ToLowerInvariant();
        var expiresAt = timeProvider.GetUtcNow().AddDays(_options.RefreshTokenDays);
        return (rawToken, hashedToken, expiresAt);
    }

    public JwksResponse GetJwksDocument()
    {
        var parameters = keyMaterial.PublicRsa.ExportParameters(false);
        return new JwksResponse(
        [
            new JwkKeyResponse(
                "RSA",
                "sig",
                SecurityAlgorithms.RsaSha256,
                keyMaterial.KeyId,
                Base64UrlEncoder.Encode(parameters.Modulus!),
                Base64UrlEncoder.Encode(parameters.Exponent!))
        ]);
    }
}
