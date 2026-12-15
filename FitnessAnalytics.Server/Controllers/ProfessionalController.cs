using System.ComponentModel.DataAnnotations;
using System.Security.Claims;
using FitnessAnalytics.Server.Data;
using FitnessAnalytics.Server.Middleware;
using FitnessAnalytics.Server.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.EntityFrameworkCore;

namespace FitnessAnalytics.Server.Controllers;

[ApiController]
[Route("api/professional")]
[EnableRateLimiting(RequestLimits.AccountData)]
public sealed class ProfessionalController(ApiContext db) : ControllerBase
{
    private int AccountId => int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);

    [HttpGet]
    public async Task<IActionResult> List(CancellationToken ct)
    {
        var accountId = AccountId;
        var cutoff = DateTimeOffset.UtcNow.AddDays(-7);
        var code = await db.Users.Where(user => user.Id == accountId).Select(user => user.ProfessionalCode).SingleAsync(ct);
        var links = await db.ProfessionalLinks.AsNoTracking()
            .Where(link => (link.OwnerId == accountId || link.ProfessionalId == accountId)
                && link.RevokedAt == null && (link.AcceptedAt != null || link.CreatedAt >= cutoff))
            .OrderByDescending(link => link.CreatedAt)
            .Select(link => new
            {
                link.Id, link.Scope, link.CreatedAt, link.AcceptedAt,
                outgoing = link.OwnerId == accountId,
                name = link.OwnerId == accountId ? link.Professional.Name : link.Owner.Name
            }).ToListAsync(ct);

        var activity = await db.ProfessionalAudits.AsNoTracking().Where(entry => entry.OwnerId == accountId)
            .OrderByDescending(entry => entry.CreatedAt).Take(50)
            .Select(entry => new { entry.Id, entry.Scope, entry.CreatedAt, name = entry.Professional == null ? null : entry.Professional.Name })
            .ToListAsync(ct);
        return Ok(new { code, links, activity });
    }

    [HttpPost("code")]
    public async Task<IActionResult> NewCode(CancellationToken ct)
    {
        var user = await db.Users.SingleAsync(user => user.Id == AccountId, ct);
        user.ProfessionalCode = Guid.NewGuid();
        await db.SaveChangesAsync(ct);
        return Ok(new { code = user.ProfessionalCode });
    }

    [HttpPost("invite")]
    public async Task<IActionResult> Invite(ProfessionalInvite request, CancellationToken ct)
    {
        var accountId = AccountId;
        var professionalId = await db.Users.Where(user => user.ProfessionalCode == request.Code &&
            user.AdultConfirmedAt != null && user.Id != accountId).Select(user => (int?)user.Id).SingleOrDefaultAsync(ct);
        if (professionalId is null) return NotFound(new { message = "Código de profissional inválido." });

        var now = DateTimeOffset.UtcNow;
        var cutoff = now.AddDays(-7);
        var existing = await db.ProfessionalLinks.SingleOrDefaultAsync(link =>
            link.OwnerId == accountId && link.ProfessionalId == professionalId && link.Scope == request.Scope
            && link.RevokedAt == null, ct);
        if (existing is not null && (existing.AcceptedAt != null || existing.CreatedAt >= cutoff))
            return NoContent();

        if (existing is not null)
        {
            existing.RevokedAt = now;
            await db.SaveChangesAsync(ct);
        }

        db.ProfessionalLinks.Add(new()
        {
            Id = Guid.NewGuid(), OwnerId = accountId, ProfessionalId = professionalId.Value,
            Scope = request.Scope, CreatedAt = now
        });
        try { await db.SaveChangesAsync(ct); }
        catch (DbUpdateException ex) when (ex.InnerException is Npgsql.PostgresException
            { SqlState: Npgsql.PostgresErrorCodes.UniqueViolation }) { return Conflict(new { message = "O convite já foi criado." }); }
        return NoContent();
    }

    [HttpPost("{id:guid}/accept")]
    public async Task<IActionResult> Accept(Guid id, CancellationToken ct)
    {
        var accountId = AccountId;
        var cutoff = DateTimeOffset.UtcNow.AddDays(-7);
        var link = await db.ProfessionalLinks.SingleOrDefaultAsync(link => link.Id == id &&
            link.ProfessionalId == accountId && link.RevokedAt == null &&
            (link.AcceptedAt != null || link.CreatedAt >= cutoff), ct);
        if (link is null) return NotFound();
        if (link.AcceptedAt is not null) return NoContent();

        link.AcceptedAt = DateTimeOffset.UtcNow;
        try { await db.SaveChangesAsync(ct); }
        catch (DbUpdateConcurrencyException) { return Conflict(new { message = "O convite mudou. Atualize a lista." }); }
        return NoContent();
    }

    [HttpDelete("{id:guid}")]
    public async Task<IActionResult> Revoke(Guid id, CancellationToken ct)
    {
        var accountId = AccountId;
        var link = await db.ProfessionalLinks.SingleOrDefaultAsync(link => link.Id == id &&
            (link.OwnerId == accountId || link.ProfessionalId == accountId), ct);
        if (link is null) return NotFound();
        if (link.RevokedAt is not null) return NoContent();

        link.RevokedAt = DateTimeOffset.UtcNow;
        try { await db.SaveChangesAsync(ct); }
        catch (DbUpdateConcurrencyException)
        {
            await db.Entry(link).ReloadAsync(ct);
            if (link.RevokedAt is not null) return NoContent();
            return Conflict(new { message = "O vínculo mudou. Atualize a lista e tente novamente." });
        }
        return NoContent();
    }
}

public sealed record ProfessionalInvite(Guid Code, [EnumDataType(typeof(ProfessionalScope))] ProfessionalScope Scope);