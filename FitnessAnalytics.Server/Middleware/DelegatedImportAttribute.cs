using System.Data;
using System.Security.Claims;
using FitnessAnalytics.Server.Data;
using FitnessAnalytics.Server.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;
using Microsoft.AspNetCore.Mvc.Infrastructure;
using Microsoft.EntityFrameworkCore;

namespace FitnessAnalytics.Server.Middleware;

[AttributeUsage(AttributeTargets.Method)]
public sealed class DelegatedImportAttribute : TypeFilterAttribute
{
    public DelegatedImportAttribute(ProfessionalScope scope, bool write = false) : base(typeof(DelegatedImportFilter))
    {
        Arguments = [scope, write];
    }
}

public sealed class DelegatedImportFilter(ApiContext db, ProfessionalScope scope, bool write) : IAsyncActionFilter
{
    internal static readonly object OwnerKey = new();

    public async Task OnActionExecutionAsync(ActionExecutingContext context, ActionExecutionDelegate next)
    {
        if (!context.RouteData.Values.TryGetValue("linkId", out var routeId) ||
            !Guid.TryParse(routeId?.ToString(), out var linkId))
        {
            await next();
            return;
        }

        var http = context.HttpContext;
        var ct = http.RequestAborted;
        var actorId = int.Parse(http.User.FindFirstValue(ClaimTypes.NameIdentifier)!);
        var relational = db.Database.IsRelational();
        await using var transaction = relational
            ? await db.Database.BeginTransactionAsync(write && scope == ProfessionalScope.Workout
                ? IsolationLevel.Serializable : IsolationLevel.ReadCommitted, ct) : null;

        // A revogação e a importação disputam o mesmo bloqueio até o fim da gravação.
        var link = relational
            ? (await db.ProfessionalLinks.FromSqlInterpolated($"""
                SELECT * FROM public.professional_links
                WHERE id = {linkId} AND professional_id = {actorId} AND scope = {(int)scope}
                  AND accepted_at IS NOT NULL AND revoked_at IS NULL
                FOR UPDATE
                """).AsNoTracking().ToListAsync(ct)).SingleOrDefault()
            : await db.ProfessionalLinks.AsNoTracking().SingleOrDefaultAsync(candidate =>
                candidate.Id == linkId && candidate.ProfessionalId == actorId && candidate.Scope == scope
                && candidate.AcceptedAt != null && candidate.RevokedAt == null, ct);

        if (link is null)
        {
            context.Result = new NotFoundObjectResult(new { message = "Vínculo profissional indisponível para esta operação." });
            return;
        }

        http.Items[OwnerKey] = link.OwnerId;
        try
        {
            var executed = await next();
            if (executed.Canceled || executed.Exception is not null ||
                executed.Result is not IStatusCodeActionResult result ||
                result.StatusCode is >= 300)
                return;

            if (write)
            {
                db.ProfessionalAudits.Add(new()
                {
                    OwnerId = link.OwnerId, ProfessionalId = actorId, Scope = scope, CreatedAt = DateTimeOffset.UtcNow
                });
                await db.SaveChangesAsync(ct);
            }
            if (transaction is not null) await transaction.CommitAsync(ct);
        }
        finally
        {
            http.Items.Remove(OwnerKey);
        }
    }
}