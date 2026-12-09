using FitnessAnalytics.Server.Authentication;
using Microsoft.AspNetCore.Antiforgery;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authentication.OpenIdConnect;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.WebUtilities;

namespace FitnessAnalytics.Server.Controllers;

[ApiController]
[Route("api/auth")]
public sealed class AuthController(IAntiforgery antiforgery, LoginProvider? provider = null) : ControllerBase
{
    [AllowAnonymous, HttpGet("session")]
    public IActionResult Session()
    {
        var authenticated = User.Identity?.IsAuthenticated == true;
        return Ok(new
        {
            authenticated,
            loginAvailable = provider != null,
            csrfToken = authenticated ? antiforgery.GetAndStoreTokens(HttpContext).RequestToken : null
        });
    }

    [AllowAnonymous, HttpGet("login")]
    public IActionResult Login([FromQuery] string? returnUrl)
    {
        if (provider == null) return StatusCode(StatusCodes.Status503ServiceUnavailable);
        var destination = Url.IsLocalUrl(returnUrl) ? returnUrl! : "/treinos";
        if (User.Identity?.IsAuthenticated == true) return LocalRedirect(destination);
        return Challenge(new AuthenticationProperties { RedirectUri = destination }, OpenIdConnectDefaults.AuthenticationScheme);
    }

    [HttpPost("logout")]
    public async Task<IActionResult> Logout()
    {
        await HttpContext.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
        if (provider == null) return LocalRedirect("/");
        return Redirect(QueryHelpers.AddQueryString(provider.Authority + "/v2/logout",
            new Dictionary<string, string?> { ["client_id"] = provider.ClientId, ["returnTo"] = provider.PublicOrigin + "/" }));
    }
}
