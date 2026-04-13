using SabLikh.Application.Contracts;

namespace SabLikh.Application.Abstractions.Services;

public interface IAuthService
{
    Task<RegisteredUserResponse> RegisterAsync(RegisterRequest request, CancellationToken cancellationToken);
    Task<AuthSessionResult> LoginAsync(LoginRequest request, CancellationToken cancellationToken);
    Task<AuthSessionResult> RefreshAsync(string refreshToken, CancellationToken cancellationToken);
    Task LogoutAsync(string refreshToken, CancellationToken cancellationToken);
    JwksResponse GetJwks();
}
