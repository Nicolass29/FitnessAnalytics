using FitnessAnalytics.Server.Data;
using FitnessAnalytics.Server.Models;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Npgsql;

namespace FitnessAnalytics.Server.Authentication;

public sealed class GoogleAccounts(ApiContext db, UserManager<User> users)
{
    public Task<bool> EmailExistsAsync(string email, CancellationToken ct)
    {
        var normalized = users.NormalizeEmail(email);
        return db.Users.AnyAsync(user => user.NormalizedEmail == normalized || user.Email!.ToLower() == email, ct);
    }

    public async Task<bool> CreateAsync(ExternalLoginInfo info, string email, string name, string? avatarUrl, CancellationToken ct)
    {
        try
        {
            await using var transaction = await db.Database.BeginTransactionAsync(ct);
            var user = new User
            {
                UserName = Guid.NewGuid().ToString("N"),
                Name = name,
                Email = email,
                EmailConfirmed = true,
                AvatarUrl = avatarUrl
            };
            if (!(await users.CreateAsync(user)).Succeeded || !(await users.AddLoginAsync(user, info)).Succeeded)
                return false;

            await transaction.CommitAsync(ct);
            return true;
        }
        catch (DbUpdateException error) when (IsAccountConflict(error))
        {
            return false;
        }
        finally
        {
            db.ChangeTracker.Clear();
        }
    }

    public async Task<bool> LinkAsync(User user, ExternalLoginInfo info, string? avatarUrl)
    {
        // O store do Identity persiste o usuário e o vínculo na mesma gravação.
        user.EmailConfirmed = true;
        user.AvatarUrl ??= avatarUrl;
        try
        {
            return (await users.AddLoginAsync(user, info)).Succeeded;
        }
        catch (DbUpdateException error) when (IsAccountConflict(error))
        {
            return false;
        }
    }

    private static bool IsAccountConflict(DbUpdateException error) => error.InnerException is PostgresException
    {
        SqlState: PostgresErrorCodes.UniqueViolation,
        ConstraintName: "ix_users_email" or "ix_users_normalized_email" or "pk_identity_user_logins"
    };
}
