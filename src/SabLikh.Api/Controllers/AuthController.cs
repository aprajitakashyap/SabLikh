using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Options;
using SabLikh.Application.Abstractions.Services;
using SabLikh.Application.Contracts;
using SabLikh.Infrastructure.Auth;

namespace SabLikh.Api.Controllers;

[ApiController]
[Route("api/v1/auth")]
public sealed class AuthController(IAuthService authService, IOptions<JwtOptions> optionsAccessor) : ControllerBase
{
    private readonly JwtOptions _options = optionsAccessor.Value;

    [HttpPost("register")]
    [AllowAnonymous]
    [ProducesResponseType<RegisteredUserResponse>(StatusCodes.Status201Created)]
    public async Task<IActionResult> Register([FromBody] RegisterRequest request, CancellationToken cancellationToken)
    {
        var response = await authService.RegisterAsync(request, cancellationToken);
        return Created($"/api/v1/users/{response.Id}", response);
    }

    [HttpPost("login")]
    [AllowAnonymous]
    [ProducesResponseType<AccessTokenResponse>(StatusCodes.Status200OK)]
    public async Task<ActionResult<AccessTokenResponse>> Login([FromBody] LoginRequest request, CancellationToken cancellationToken)
    {
        var session = await authService.LoginAsync(request, cancellationToken);
        SetRefreshTokenCookie(session.RefreshToken);
        return Ok(session.Payload);
    }

    [HttpPost("refresh")]
    [AllowAnonymous]
    [ProducesResponseType<AccessTokenResponse>(StatusCodes.Status200OK)]
    public async Task<ActionResult<AccessTokenResponse>> Refresh(CancellationToken cancellationToken)
    {
        var refreshToken = Request.Cookies[_options.CookieName] ?? string.Empty;
        var session = await authService.RefreshAsync(refreshToken, cancellationToken);
        SetRefreshTokenCookie(session.RefreshToken);
        return Ok(session.Payload);
    }

    [HttpPost("logout")]
    [Authorize]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> Logout(CancellationToken cancellationToken)
    {
        var refreshToken = Request.Cookies[_options.CookieName] ?? string.Empty;
        await authService.LogoutAsync(refreshToken, cancellationToken);
        Response.Cookies.Delete(_options.CookieName);
        return NoContent();
    }

    private void SetRefreshTokenCookie(string refreshToken)
    {
        Response.Cookies.Append(_options.CookieName, refreshToken, new CookieOptions
        {
            HttpOnly = true,
            Secure = true,
            SameSite = SameSiteMode.Strict,
            Expires = DateTimeOffset.UtcNow.AddDays(_options.RefreshTokenDays),
            Path = "/"
        });
    }
}
