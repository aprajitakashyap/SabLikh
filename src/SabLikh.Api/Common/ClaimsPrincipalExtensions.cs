using System.Security.Claims;
using SabLikh.Application.Common.Exceptions;

namespace SabLikh.Api.Common;

public static class ClaimsPrincipalExtensions
{
    public static Guid GetUserId(this ClaimsPrincipal principal)
    {
        var subject = principal.FindFirstValue(ClaimTypes.NameIdentifier)
            ?? principal.FindFirstValue("sub")
            ?? principal.FindFirstValue("http://schemas.xmlsoap.org/ws/2005/05/identity/claims/nameidentifier");

        return Guid.TryParse(subject, out var userId)
            ? userId
            : throw new UnauthorizedException("Authenticated user id could not be resolved.");
    }
}
