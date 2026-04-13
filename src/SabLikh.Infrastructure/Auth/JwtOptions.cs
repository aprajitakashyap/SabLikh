namespace SabLikh.Infrastructure.Auth;

public sealed class JwtOptions
{
    public const string SectionName = "Jwt";

    public string Issuer { get; set; } = "SabLikh";
    public string Audience { get; set; } = "SabLikh.Client";
    public string? PrivateKeyPem { get; set; }
    public string? PublicKeyPem { get; set; }
    public int AccessTokenMinutes { get; set; } = 15;
    public int RefreshTokenDays { get; set; } = 7;
    public string CookieName { get; set; } = "sablikh.refresh";
}
