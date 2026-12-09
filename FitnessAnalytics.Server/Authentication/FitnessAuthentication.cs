using System.Security.Claims;
using FitnessAnalytics.Server.Services;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authentication.OpenIdConnect;

namespace FitnessAnalytics.Server.Authentication;

public sealed record LoginProvider(string Authority, string PublicOrigin, string ClientId);

public static class FitnessAuthentication
{
    public static void AddFitnessAuthentication(this IServiceCollection services, IConfiguration config)
    {
        services.AddHttpContextAccessor();
        services.AddAuthorization();
        services.AddAntiforgery(options =>
        {
            options.HeaderName = "X-CSRF-Token";
            options.Cookie.Name = "__Host-fitness-csrf";
            options.Cookie.SecurePolicy = CookieSecurePolicy.Always;
        });
        var auth = services.AddAuthentication(CookieAuthenticationDefaults.AuthenticationScheme)
            .AddCookie(options =>
            {
                options.Cookie.Name = "__Host-fitness-session";
                options.Cookie.HttpOnly = true;
                options.Cookie.SecurePolicy = CookieSecurePolicy.Always;
                options.Cookie.SameSite = SameSiteMode.Lax;
                options.ExpireTimeSpan = TimeSpan.FromHours(8);
                options.SlidingExpiration = false;
                options.Events.OnRedirectToLogin = context =>
                {
                    context.Response.StatusCode = StatusCodes.Status401Unauthorized;
                    return Task.CompletedTask;
                };
                options.Events.OnRedirectToAccessDenied = context =>
                {
                    context.Response.StatusCode = StatusCodes.Status403Forbidden;
                    return Task.CompletedTask;
                };
            });

        var section = config.GetSection("Auth0");
        if (!section.Exists()) return;
        var authority = ReadOrigin(section, "Authority");
        var origin = ReadOrigin(section, "PublicOrigin");
        var clientId = section["ClientId"];
        var secret = section["ClientSecret"];
        if (string.IsNullOrWhiteSpace(clientId) || string.IsNullOrWhiteSpace(secret) ||
            string.IsNullOrWhiteSpace(config.GetConnectionString("DefaultConnection")))
            throw new InvalidOperationException("Configure Auth0:ClientId, Auth0:ClientSecret e a conexão PostgreSQL.");

        services.AddSingleton(new LoginProvider(authority, origin, clientId));
        auth.AddOpenIdConnect(options =>
        {
            options.Authority = authority;
            options.ClientId = clientId;
            options.ClientSecret = secret;
            options.ResponseType = "code";
            options.UsePkce = true;
            options.MapInboundClaims = false;
            options.Scope.Add("email");
            options.CallbackPath = "/api/auth/callback";
            options.Events.OnRedirectToIdentityProvider = context =>
            {
                context.ProtocolMessage.RedirectUri = origin + "/api/auth/callback";
                return Task.CompletedTask;
            };
            options.Events.OnTicketReceived = async context =>
            {
                var principal = context.Principal!;
                var subject = principal.FindFirst("sub");
                if (subject != null && !string.IsNullOrEmpty(subject.Value))
                {
                    var registration = context.HttpContext.RequestServices.GetRequiredService<IdentityRegistration>();
                    var id = await registration.ResolveAsync(subject.Issuer, subject.Value, principal, context.HttpContext.RequestAborted);
                    if (id.HasValue)
                    {
                        context.Principal = new ClaimsPrincipal(new ClaimsIdentity(
                            [new Claim(ClaimTypes.NameIdentifier, id.Value.ToString())],
                            CookieAuthenticationDefaults.AuthenticationScheme));
                        return;
                    }
                }
                context.HandleResponse();
                context.Response.Redirect("/entrar?erro=cadastro");
            };
            options.Events.OnRemoteFailure = context =>
            {
                context.HandleResponse();
                context.Response.Redirect("/entrar?erro=login");
                return Task.CompletedTask;
            };
        });
    }

    private static string ReadOrigin(IConfiguration section, string key)
    {
        if (!Uri.TryCreate(section[key], UriKind.Absolute, out var uri) || uri.Scheme != Uri.UriSchemeHttps ||
            uri.PathAndQuery != "/" || uri.Fragment.Length != 0 || uri.UserInfo.Length != 0)
            throw new InvalidOperationException($"Configure Auth0:{key} como uma origem HTTPS.");
        return uri.GetLeftPart(UriPartial.Authority);
    }
}
