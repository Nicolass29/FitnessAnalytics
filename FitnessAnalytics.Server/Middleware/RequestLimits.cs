using System.Globalization;
using System.Security.Claims;
using System.Threading.RateLimiting;
using Microsoft.AspNetCore.Http.Timeouts;
using Microsoft.AspNetCore.RateLimiting;

namespace FitnessAnalytics.Server.Middleware;

internal static class RequestLimits
{
    internal const string Authentication = "authentication";
    internal const string Imports = "spreadsheet-imports";
    internal const string AccountData = "account-data";

    internal static void AddFitnessRequestLimits(this IServiceCollection services)
    {
        services.AddRequestTimeouts(options => options.AddPolicy(Imports, new RequestTimeoutPolicy
        {
            Timeout = TimeSpan.FromSeconds(15),
            TimeoutStatusCode = StatusCodes.Status504GatewayTimeout,
            WriteTimeoutResponse = context => context.Response.WriteAsJsonAsync(new
            {
                message = "A importação demorou mais de 15 segundos. Remova o conteúdo desnecessário do arquivo e tente novamente."
            })
        }));

        services.AddRateLimiter(options =>
        {
            options.RejectionStatusCode = StatusCodes.Status429TooManyRequests;
            options.OnRejected = async (context, ct) =>
            {
                var response = context.HttpContext.Response;
                response.Headers.CacheControl = "no-store";
                if (context.Lease.TryGetMetadata(MetadataName.RetryAfter, out var retryAfter))
                    response.Headers.RetryAfter = Math.Ceiling(retryAfter.TotalSeconds).ToString(CultureInfo.InvariantCulture);

                await response.WriteAsJsonAsync(new { message = "Muitas solicitações. Aguarde um pouco e tente novamente." }, ct);
            };

            options.AddPolicy(Authentication, context => PerMinute(
                context.Connection.RemoteIpAddress?.MapToIPv6().ToString() ?? "unknown", 30));
            options.AddPolicy(AccountData, context => PerMinute(
                context.User.FindFirstValue(ClaimTypes.NameIdentifier) ?? "unknown", 15));
            options.AddPolicy(Imports, context => PerMinute(
                context.User.FindFirstValue(ClaimTypes.NameIdentifier) ?? "unknown", 12));
        });
    }

    private static RateLimitPartition<string> PerMinute(string key, int permits) =>
        RateLimitPartition.GetSlidingWindowLimiter(key, _ => new SlidingWindowRateLimiterOptions
        {
            PermitLimit = permits,
            Window = TimeSpan.FromMinutes(1),
            SegmentsPerWindow = 6,
            QueueLimit = 0
        });
}
