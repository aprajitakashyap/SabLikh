using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SabLikh.Application.Abstractions.Services;
using SabLikh.Application.Contracts;

namespace SabLikh.Api.Controllers;

[ApiController]
[AllowAnonymous]
[ApiExplorerSettings(IgnoreApi = true)]
[Route(".well-known/jwks.json")]
public sealed class JwksController(IAuthService authService) : ControllerBase
{
    [HttpGet]
    public ActionResult<JwksResponse> Get() => Ok(authService.GetJwks());
}
