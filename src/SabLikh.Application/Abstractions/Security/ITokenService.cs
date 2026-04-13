using SabLikh.Application.Contracts;
using SabLikh.Domain.Entities;

namespace SabLikh.Application.Abstractions.Security;

public interface ITokenService
{
    AccessTokenResponse CreateAccessToken(User user);
    (string RawToken, string TokenHash, DateTimeOffset ExpiresAt) CreateRefreshToken();
    JwksResponse GetJwksDocument();
}
