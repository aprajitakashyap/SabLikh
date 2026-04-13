using SabLikh.Application.Abstractions.Persistence;
using SabLikh.Application.Abstractions.Security;
using SabLikh.Application.Abstractions.Services;
using SabLikh.Application.Common.Exceptions;
using SabLikh.Application.Contracts;
using SabLikh.Domain.Entities;

namespace SabLikh.Application.Services;

public sealed class AuthService(
    IUserRepository userRepository,
    IRefreshTokenRepository refreshTokenRepository,
    IPasswordHasher passwordHasher,
    ITokenService tokenService,
    IUnitOfWork unitOfWork,
    TimeProvider timeProvider) : IAuthService
{
    private const int PasswordMinLength = 8;
    private const int MaxFailedAttempts = 5;
    private static readonly TimeSpan LockoutDuration = TimeSpan.FromMinutes(15);

    public async Task<RegisteredUserResponse> RegisterAsync(RegisterRequest request, CancellationToken cancellationToken)
    {
        ValidateRegister(request);

        var normalizedEmail = request.Email.Trim().ToLowerInvariant();
        if (await userRepository.EmailExistsAsync(normalizedEmail, cancellationToken))
        {
            throw new ConflictException("An account with that email already exists.");
        }

        var now = timeProvider.GetUtcNow();
        var user = new User
        {
            Email = normalizedEmail,
            PasswordHash = passwordHasher.HashPassword(request.Password),
            CreatedAt = now,
            UpdatedAt = now
        };

        await userRepository.AddAsync(user, cancellationToken);
        await unitOfWork.SaveChangesAsync(cancellationToken);

        return new RegisteredUserResponse(user.Id, user.Email, user.CreatedAt);
    }

    public async Task<AuthSessionResult> LoginAsync(LoginRequest request, CancellationToken cancellationToken)
    {
        var normalizedEmail = request.Email.Trim().ToLowerInvariant();
        var user = await userRepository.GetByEmailAsync(normalizedEmail, cancellationToken)
            ?? throw new UnauthorizedException("Invalid email or password.");

        var now = timeProvider.GetUtcNow();
        if (user.LockoutEndAt.HasValue && user.LockoutEndAt > now)
        {
            throw new UnauthorizedException("Your account is temporarily locked. Try again later.");
        }

        if (!passwordHasher.VerifyPassword(request.Password, user.PasswordHash))
        {
            user.FailedLoginAttempts += 1;
            if (user.FailedLoginAttempts >= MaxFailedAttempts)
            {
                user.LockoutEndAt = now.Add(LockoutDuration);
                user.FailedLoginAttempts = 0;
            }

            user.UpdatedAt = now;
            await unitOfWork.SaveChangesAsync(cancellationToken);
            throw new UnauthorizedException("Invalid email or password.");
        }

        user.FailedLoginAttempts = 0;
        user.LockoutEndAt = null;
        user.UpdatedAt = now;

        var accessToken = tokenService.CreateAccessToken(user);
        var refreshToken = tokenService.CreateRefreshToken();

        await refreshTokenRepository.AddAsync(new RefreshToken
        {
            UserId = user.Id,
            TokenHash = refreshToken.TokenHash,
            ExpiresAt = refreshToken.ExpiresAt,
            CreatedAt = now
        }, cancellationToken);

        await unitOfWork.SaveChangesAsync(cancellationToken);

        return new AuthSessionResult(accessToken, refreshToken.RawToken);
    }

    public async Task<AuthSessionResult> RefreshAsync(string refreshToken, CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(refreshToken))
        {
            throw new UnauthorizedException("Refresh token is required.");
        }

        var hashedToken = Hash(refreshToken);
        var storedToken = await refreshTokenRepository.GetByHashAsync(hashedToken, cancellationToken)
            ?? throw new UnauthorizedException("Refresh token is invalid or expired.");

        var now = timeProvider.GetUtcNow();
        if (storedToken.RevokedAt.HasValue || storedToken.ExpiresAt <= now)
        {
            if (storedToken.RevokedAt.HasValue)
            {
                await refreshTokenRepository.RevokeAllForUserAsync(storedToken.UserId, now, cancellationToken);
                await unitOfWork.SaveChangesAsync(cancellationToken);
            }

            throw new UnauthorizedException("Refresh token is invalid or expired.");
        }

        storedToken.RevokedAt = now;

        var user = await userRepository.GetByIdAsync(storedToken.UserId, cancellationToken)
            ?? throw new UnauthorizedException("Associated user could not be found.");

        var accessToken = tokenService.CreateAccessToken(user);
        var rotatedRefreshToken = tokenService.CreateRefreshToken();

        await refreshTokenRepository.AddAsync(new RefreshToken
        {
            UserId = user.Id,
            TokenHash = rotatedRefreshToken.TokenHash,
            ExpiresAt = rotatedRefreshToken.ExpiresAt,
            CreatedAt = now
        }, cancellationToken);

        await unitOfWork.SaveChangesAsync(cancellationToken);

        return new AuthSessionResult(accessToken, rotatedRefreshToken.RawToken);
    }

    public async Task LogoutAsync(string refreshToken, CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(refreshToken))
        {
            return;
        }

        var hashedToken = Hash(refreshToken);
        var storedToken = await refreshTokenRepository.GetByHashAsync(hashedToken, cancellationToken);
        if (storedToken is null || storedToken.RevokedAt.HasValue)
        {
            return;
        }

        storedToken.RevokedAt = timeProvider.GetUtcNow();
        await unitOfWork.SaveChangesAsync(cancellationToken);
    }

    public JwksResponse GetJwks() => tokenService.GetJwksDocument();

    private static void ValidateRegister(RegisterRequest request)
    {
        var errors = new Dictionary<string, string[]>();

        if (!request.Email.Contains('@', StringComparison.Ordinal))
        {
            errors["email"] = ["A valid email address is required."];
        }

        if (request.Password.Length < PasswordMinLength || !request.Password.Any(char.IsDigit))
        {
            errors["password"] = ["Password must be at least 8 characters and include at least one digit."];
        }

        if (errors.Count > 0)
        {
            throw new RequestValidationException(errors);
        }
    }

    private static string Hash(string rawToken)
    {
        var bytes = System.Security.Cryptography.SHA256.HashData(System.Text.Encoding.UTF8.GetBytes(rawToken));
        return Convert.ToHexString(bytes).ToLowerInvariant();
    }
}
