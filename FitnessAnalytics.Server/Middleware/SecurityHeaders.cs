namespace FitnessAnalytics.Server.Middleware;

internal static class SecurityHeaders
{
    internal static void UseFitnessSecurityHeaders(this WebApplication app, Uri? publicOrigin)
    {
        var apiOrigin = publicOrigin is null ? "" : " " + publicOrigin.GetLeftPart(UriPartial.Authority);
        // O vínculo com Google começa com um formulário local seguido de redirecionamento.
        var policy = "default-src 'self'; base-uri 'none'; object-src 'none'; frame-ancestors 'none'; " +
            "frame-src 'none'; script-src 'self'; style-src 'self'; style-src-attr 'unsafe-inline'; " +
            $"connect-src 'self'{apiOrigin}; form-action 'self'{apiOrigin} https://accounts.google.com; " +
            $"img-src 'self'{apiOrigin} data: blob: https://*.googleusercontent.com https://*.ggpht.com";

        app.Use((context, next) =>
        {
            context.Response.OnStarting(() =>
            {
                var headers = context.Response.Headers;
                headers.ContentSecurityPolicy = policy;
                headers.XFrameOptions = "DENY";
                headers.XContentTypeOptions = "nosniff";
                headers["Referrer-Policy"] = "no-referrer";
                headers["Permissions-Policy"] = "camera=(), microphone=(), geolocation=(), payment=(), usb=()";
                return Task.CompletedTask;
            });
            return next(context);
        });
    }
}
