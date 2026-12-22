using System.Security.Claims;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Identity;

namespace FitnessAnalytics.Server.Authentication;

public sealed record GoogleLoginConfiguration(string FrontendOrigin);

internal static class FitnessGoogleAuthentication
{
    internal const string Destination = "fitness.google.destination";
    internal const string Linking = "fitness.google.linking";
    internal const string Flow = "fitness.google.flow";
    internal const string VerifiedEmail = "email_verified";
    internal const string HostedDomain = "hd";
    internal const string Picture = "picture";

    internal static void AddFitnessGoogle(this IServiceCollection services, IConfiguration config)
    {
        services.AddScoped<GoogleAccounts>();
        var section = config.GetSection("Authentication:Google");
        if (!section.GetValue("Enabled", true)) return;
        var clientId = section["ClientId"];
        var clientSecret = section["ClientSecret"];
        if (string.IsNullOrWhiteSpace(clientId) && string.IsNullOrWhiteSpace(clientSecret)) return;
        if (string.IsNullOrWhiteSpace(clientId) || string.IsNullOrWhiteSpace(clientSecret))
            throw new InvalidOperationException("Configure Authentication:Google:ClientId e Authentication:Google:ClientSecret.");

        var frontendOrigin = config["Frontend:Origin"]?.TrimEnd('/') ?? "";
        if (frontendOrigin.Length > 0 &&
            (!Uri.TryCreate(frontendOrigin, UriKind.Absolute, out var uri) || uri.Scheme != Uri.UriSchemeHttps ||
             uri.PathAndQuery != "/" || uri.Fragment.Length > 0 || uri.UserInfo.Length > 0))
            throw new InvalidOperationException("Configure Frontend:Origin como uma origem HTTPS.");

        services.AddSingleton(new GoogleLoginConfiguration(frontendOrigin));
        services.ConfigureExternalCookie(options =>
        {
            options.Cookie.Name = "__Host-fitness-external";
            options.Cookie.Path = "/";
            options.Cookie.HttpOnly = true;
            options.Cookie.SecurePolicy = CookieSecurePolicy.Always;
            options.Cookie.SameSite = SameSiteMode.Lax;
        });

        services.AddAuthentication().AddGoogle(options =>
        {
            options.ClientId = clientId;
            options.ClientSecret = clientSecret;
            options.SignInScheme = IdentityConstants.ExternalScheme;
            options.CallbackPath = "/api/auth/google/oauth-response";
            options.UserInformationEndpoint = "https://openidconnect.googleapis.com/v1/userinfo";
            options.UsePkce = true;
            options.SaveTokens = false;
            options.Scope.Clear();
            options.Scope.Add("openid");
            options.Scope.Add("profile");
            options.Scope.Add("email");
            options.ClaimActions.Clear();
            options.ClaimActions.MapJsonKey(ClaimTypes.NameIdentifier, "sub");
            options.ClaimActions.MapJsonKey(ClaimTypes.Name, "name");
            options.ClaimActions.MapJsonKey(ClaimTypes.Email, "email");
            options.ClaimActions.MapJsonKey(VerifiedEmail, VerifiedEmail);
            options.ClaimActions.MapJsonKey(HostedDomain, HostedDomain);
            options.ClaimActions.MapJsonKey(Picture, Picture);
            options.Events.OnRemoteFailure = context =>
            {
                var reason = context.Failure?.Data["error"] switch
                {
                    "invalid_client" => "invalid_client",
                    "invalid_grant" => "invalid_grant",
                    "access_denied" => "access_denied",
                    "redirect_uri_mismatch" => "redirect_uri_mismatch",
                    _ when context.Failure is HttpRequestException { StatusCode: null } => "provider_connection_failed",
                    _ when context.Failure is HttpRequestException => "provider_http_error",
                    _ when context.Failure?.Message == "Correlation failed." => "correlation_failed",
                    _ => "remote_authentication_failed"
                };

                // A exceção do provedor pode conter o corpo da resposta. Registre só a categoria.
                var logger = context.HttpContext.RequestServices.GetRequiredService<ILogger<GoogleLoginConfiguration>>();
                logger.LogWarning("O login com Google falhou. Motivo {Reason}.", reason);
                context.HandleResponse();
                context.Response.Headers.CacheControl = "no-store";
                context.Response.Redirect(frontendOrigin + "/?google=falha");
                return Task.CompletedTask;
            };
        });
    }
}
