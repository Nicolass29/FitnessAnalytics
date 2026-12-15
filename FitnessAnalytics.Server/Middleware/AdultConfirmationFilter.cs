using System.Security.Claims;
using FitnessAnalytics.Server.Data;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;
using Microsoft.EntityFrameworkCore;

namespace FitnessAnalytics.Server.Middleware;

[AttributeUsage(AttributeTargets.Method)]
public sealed class AllowPendingAdultConfirmationAttribute : Attribute;

public sealed class AdultConfirmationFilter(ApiContext db) : IAsyncResourceFilter
{
    public async Task OnResourceExecutionAsync(ResourceExecutingContext context, ResourceExecutionDelegate next)
    {
        var http = context.HttpContext;
        var metadata = http.GetEndpoint()?.Metadata;
        if (metadata?.GetMetadata<IAllowAnonymous>() is not null ||
            metadata?.GetMetadata<AllowPendingAdultConfirmationAttribute>() is not null)
        {
            await next();
            return;
        }

        if (!int.TryParse(http.User.FindFirstValue(ClaimTypes.NameIdentifier), out var userId))
        {
            context.Result = new UnauthorizedObjectResult(new { message = "Entre para continuar." });
            return;
        }

        var account = await db.Users.Where(user => user.Id == userId)
            .Select(user => new { user.AdultConfirmedAt }).SingleOrDefaultAsync(http.RequestAborted);
        if (account is null)
        {
            context.Result = new UnauthorizedObjectResult(new { message = "Entre para continuar." });
            return;
        }

        if (account.AdultConfirmedAt.HasValue)
        {
            await next();
            return;
        }

        context.Result = new ObjectResult(new
        {
            message = "Confirme que você tem 18 anos ou mais para continuar.",
            code = "adult_confirmation_required"
        }) { StatusCode = StatusCodes.Status403Forbidden };
    }
}