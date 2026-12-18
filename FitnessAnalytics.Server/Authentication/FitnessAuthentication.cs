using FitnessAnalytics.Server.Data;
using FitnessAnalytics.Server.Models;
using FitnessAnalytics.Server.Services;
using Microsoft.AspNetCore.Authentication.OpenIdConnect;
using Microsoft.AspNetCore.Identity;
using System.Security.Claims;

namespace FitnessAnalytics.Server.Authentication;

public sealed record LoginProvider(string Authority, string PublicOrigin, string ClientId);

public static class FitnessAuthentication
{
    internal const string ExternalSession = "fitness.external";
    internal const string SignedInAt = "ritmado_signed_in_at";

    public static void AddFitnessAuthentication(this IServiceCollection services, IConfiguration config)
    {
        var pilot = new PilotAccess(config);
        services.AddSingleton(pilot);

        services.AddIdentity<User, IdentityRole<int>>(options =>
        {
            options.User.RequireUniqueEmail = true;
            options.Password.RequiredLength = 12;
            options.Password.RequireDigit = true;
            options.Password.RequireLowercase = true;
            options.Password.RequireUppercase = true;
            options.Password.RequireNonAlphanumeric = true;
            options.Lockout.AllowedForNewUsers = true;
            options.Lockout.MaxFailedAccessAttempts = 5;
            options.Lockout.DefaultLockoutTimeSpan = TimeSpan.FromMinutes(15);
        }).AddEntityFrameworkStores<ApiContext>()
            .AddErrorDescriber<PortugueseIdentityErrors>();

        services.AddAuthorization();
        services.AddAntiforgery(options =>
        {
            options.HeaderName = "X-CSRF-Token";
            options.Cookie.Name = "__Host-fitness-csrf";
            options.Cookie.Path = "/";
            options.Cookie.SameSite = SameSiteMode.Lax;
            options.Cookie.SecurePolicy = CookieSecurePolicy.Always;
        });

        services.ConfigureApplicationCookie(options =>
        {
            options.Cookie.Name = pilot.Enabled ? "__Host-fitness-pilot-session" : "__Host-fitness-session";
            options.Cookie.Path = "/";
            options.Cookie.HttpOnly = true;
            options.Cookie.SecurePolicy = CookieSecurePolicy.Always;
            options.Cookie.SameSite = SameSiteMode.Lax;
            options.ExpireTimeSpan = TimeSpan.FromHours(8);
            options.SlidingExpiration = false;
            options.Events.OnSigningIn = context =>
            {
                if (context.Properties.GetString(SignedInAt) is null)
                    context.Properties.SetString(SignedInAt, DateTimeOffset.UtcNow.ToUnixTimeSeconds().ToString(System.Globalization.CultureInfo.InvariantCulture));
                return Task.CompletedTask;
            };
            if (pilot.Enabled)
            {
                options.Events.OnValidatePrincipal = async context =>
                {
                    await SecurityStampValidator.ValidatePrincipalAsync(context);
                    if (!pilot.Allows(context.Principal?.FindFirstValue(ClaimTypes.Email)))
                    {
                        context.RejectPrincipal();
                    }
                };
            }

            options.Events.OnRedirectToLogin = context =>
            {
                context.Response.StatusCode = StatusCodes.Status401Unauthorized;
                context.Response.Headers.CacheControl = "no-store";
                return context.Response.WriteAsJsonAsync(new { authenticated = false, message = "Entre para continuar." });
            };
            options.Events.OnRedirectToAccessDenied = context =>
            {
                context.Response.StatusCode = StatusCodes.Status403Forbidden;
                context.Response.Headers.CacheControl = "no-store";
                return context.Response.WriteAsJsonAsync(new { message = "Você não tem permissão para acessar este recurso." });
            };
        });

        services.AddFitnessGoogle(config);
        if (pilot.Enabled) return;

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
        services.AddAuthentication().AddOpenIdConnect(options =>
        {
            options.SignInScheme = IdentityConstants.ApplicationScheme;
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
                var subject = context.Principal?.FindFirst("sub");
                if (subject is not null && subject.Value.Length > 0)
                {
                    var scope = context.HttpContext.RequestServices;
                    var registration = scope.GetRequiredService<IdentityRegistration>();
                    var id = await registration.ResolveAsync(subject.Issuer, subject.Value, context.Principal!,
                        context.HttpContext.RequestAborted);
                    if (id is int userId)
                    {
                        var users = scope.GetRequiredService<UserManager<User>>();
                        var user = await users.FindByIdAsync(userId.ToString());
                        if (user is not null)
                        {
                            var signIn = scope.GetRequiredService<SignInManager<User>>();
                            context.Principal = await signIn.CreateUserPrincipalAsync(user);
                            context.Properties!.Items[ExternalSession] = "true";
                            return;
                        }
                    }
                }
                context.HandleResponse();
                context.Response.Redirect("/login?erro=cadastro");
            };
            options.Events.OnRemoteFailure = context =>
            {
                context.HandleResponse();
                context.Response.Redirect("/login?erro=login");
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
