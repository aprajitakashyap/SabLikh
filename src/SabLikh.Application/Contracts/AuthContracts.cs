namespace SabLikh.Application.Contracts;

public sealed record RegisterRequest(string Email, string Password);

public sealed record LoginRequest(string Email, string Password);

public sealed record RegisteredUserResponse(Guid Id, string Email, DateTimeOffset CreatedAt);

public sealed record UserSummaryResponse(Guid Id, string Email);

public sealed record AccessTokenResponse(string AccessToken, int ExpiresIn, UserSummaryResponse User);

public sealed record AuthSessionResult(AccessTokenResponse Payload, string RefreshToken);

public sealed record JwkKeyResponse(
    string Kty,
    string Use,
    string Alg,
    string Kid,
    string N,
    string E);

public sealed record JwksResponse(IReadOnlyList<JwkKeyResponse> Keys);
