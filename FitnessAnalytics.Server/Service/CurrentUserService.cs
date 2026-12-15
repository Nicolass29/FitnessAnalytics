using System.Security.Claims;
using FitnessAnalytics.Server.Data;
using FitnessAnalytics.Server.Models;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Npgsql;

namespace FitnessAnalytics.Server.Services;

public sealed class CurrentUserService(IHttpContextAccessor http) : ICurrentUserService
{
    public Task<int> GetUserIdAsync(CancellationToken ct)
    {
        if (http.HttpContext?.Items[FitnessAnalytics.Server.Middleware.DelegatedImportFilter.OwnerKey] is int ownerId)
            return Task.FromResult(ownerId);

        var id = http.HttpContext?.User.FindFirstValue(ClaimTypes.NameIdentifier);
        return Task.FromResult(int.Parse(id ?? throw new InvalidOperationException("Sessão sem usuário.")));
    }
}

public sealed class IdentityRegistration(ApiContext db, ILookupNormalizer normalizer)
{
    public async Task<int?> ResolveAsync(string issuer, string subject, ClaimsPrincipal principal, CancellationToken ct)
    {
        var identity = db.UserIdentities.Where(i => i.Issuer == issuer && i.Subject == subject)
            .Select(i => (int?)i.UserId);
        var existing = await identity.SingleOrDefaultAsync(ct);
        if (existing.HasValue) return existing;

        var email = principal.FindFirstValue("email")?.Trim().ToLowerInvariant();
        if (!bool.TryParse(principal.FindFirstValue("email_verified"), out var verified) || !verified ||
            string.IsNullOrEmpty(email) || email.Length > 200) return null;

        // Um e-mail coincidente nunca concede acesso a um perfil anterior.
        var normalizedEmail = normalizer.NormalizeEmail(email);
        if (await db.Users.AnyAsync(u => u.NormalizedEmail == normalizedEmail || u.Email!.ToLower() == email, ct))
            return await identity.SingleOrDefaultAsync(ct);
        var name = principal.FindFirstValue("name")?.Trim();
        var userName = Guid.NewGuid().ToString("N");
        var user = new User
        {
            Email = email,
            NormalizedEmail = normalizedEmail,
            EmailConfirmed = true,
            Name = string.IsNullOrEmpty(name) ? email.Split('@')[0] : name,
            UserName = userName,
            NormalizedUserName = normalizer.NormalizeName(userName),
            SecurityStamp = Guid.NewGuid().ToString("N")
        };
        if (user.Name.Length > 120) user.Name = user.Name[..120];
        db.UserIdentities.Add(new UserIdentity { Issuer = issuer, Subject = subject, User = user });
        try
        {
            await db.SaveChangesAsync(ct);
            return user.Id;
        }
        catch (DbUpdateException ex) when (ex.InnerException is PostgresException { SqlState: PostgresErrorCodes.UniqueViolation })
        {
            // A gravação das duas entidades é atômica. Um login simultâneo pode ter criado o vínculo.
            return await identity.SingleOrDefaultAsync(ct);
        }
    }
}
