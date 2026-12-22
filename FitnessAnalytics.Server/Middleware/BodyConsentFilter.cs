using FitnessAnalytics.Server.Data;
using FitnessAnalytics.Server.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;

namespace FitnessAnalytics.Server.Middleware;

public sealed class BodyConsentFilter(ApiContext db, ICurrentUserService currentUser) : IAsyncResourceFilter, IAsyncActionFilter
{
    public async Task OnResourceExecutionAsync(ResourceExecutingContext context, ResourceExecutionDelegate next)
    {
        var ct = context.HttpContext.RequestAborted;
        var id = await currentUser.GetUserIdAsync(ct);
        if (!await BodyConsent.IsActiveAsync(db, id, ct))
        {
            context.Result = ConsentRequired();
            return;
        }
        await next();
    }

    public async Task OnActionExecutionAsync(ActionExecutingContext context, ActionExecutionDelegate next)
    {
        if (HttpMethods.IsGet(context.HttpContext.Request.Method))
        {
            await next();
            return;
        }
        var ct = context.HttpContext.RequestAborted;
        var id = await currentUser.GetUserIdAsync(ct);
        await using var transaction = await BodyConsent.LockAsync(db, id, ct);
        if (!await BodyConsent.IsActiveAsync(db, id, ct))
        {
            context.Result = ConsentRequired();
            return;
        }
        var result = await next();
        if (transaction != null && result.Exception == null)
            await transaction.CommitAsync(ct);
    }

    private static ObjectResult ConsentRequired() =>
        new(new { message = BodyConsent.RequiredMessage }) { StatusCode = StatusCodes.Status403Forbidden };
}
