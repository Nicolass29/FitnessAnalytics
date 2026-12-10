using FitnessAnalytics.Server.Data;
using FitnessAnalytics.Server.Dtos.Users;
using FitnessAnalytics.Server.Exceptions;
using FitnessAnalytics.Server.Models;
using Microsoft.EntityFrameworkCore;
using FitnessAnalytics.Server.Helpers;
using Npgsql;

namespace FitnessAnalytics.Server.Services;

public class UserService : IUserService
{
    // Se o seu DbContext gerado pelo scaffold tiver outro nome, ajuste aqui.
    private readonly ApiContext _db;
    private readonly ICurrentUserService _currentUser;

    public UserService(ApiContext db, ICurrentUserService currentUser)
    {
        _db = db;
        _currentUser = currentUser;
    }

    public async Task<UserResponse> GetProfileAsync(CancellationToken ct)
    {
        var userId = await _currentUser.GetUserIdAsync(ct);

        var user = await _db.Users
            .AsNoTracking()
            .FirstOrDefaultAsync(u => u.Id == userId, ct)
            ?? throw new NotFoundException("Usuário não encontrado.");

        var weight = await LatestEvaluations(userId).Select(e => (decimal?)e.WeightKg).FirstOrDefaultAsync(ct);
        return ToResponse(user, weight);
    }

    public async Task<UserResponse> UpdateProfileAsync(UpdateProfileRequest request, CancellationToken ct)
    {
        var userId = await _currentUser.GetUserIdAsync(ct);

        var user = await _db.Users
            .FirstOrDefaultAsync(u => u.Id == userId, ct)
            ?? throw new NotFoundException("Usuário não encontrado.");

        user.Name = request.Name.Trim();
        user.BirthDate = request.BirthDate;
        user.Sex = NormalizeSex(request.Sex);
        user.HeightM = request.HeightM;

        if (request.FitnessGoal is not null)
            user.FitnessGoal = request.FitnessGoal.Length == 0 ? null : request.FitnessGoal;

        if (request.ContactEmail is not null)
            user.ContactEmail = request.ContactEmail.Trim();

        var latest = await LatestEvaluations(userId).FirstOrDefaultAsync(ct);
        var today = DateOnly.FromDateTime(DateTime.Today);
        if (request.WeightKg is decimal weight && latest?.WeightKg != weight)
        {
            if (latest?.Date != today)
            {
                latest = new BodyEvaluation { UserId = userId, Date = today, IsProfileWeightOnly = true };
                _db.BodyEvaluations.Add(latest);
            }
            latest.WeightKg = weight;
            latest.Bmi = EvaluationService.CalculateBmi(weight, user.HeightM);
        }
        user.OnboardingCompleted = user.HasCompleteOnboarding(latest?.WeightKg, today);

        try
        {
            await _db.SaveChangesAsync(ct);
        }
        catch (DbUpdateConcurrencyException)
        {
            throw new ConflictException("Uma medida foi alterada. Recarregue o perfil e tente novamente.");
        }
        catch (DbUpdateException ex) when (ex.InnerException is PostgresException { SqlState: PostgresErrorCodes.UniqueViolation })
        {
            throw new ConflictException("Uma medida foi salva ao mesmo tempo. Recarregue o perfil e tente novamente.");
        }

        return ToResponse(user, latest?.WeightKg);
    }

    private IOrderedQueryable<BodyEvaluation> LatestEvaluations(int userId) =>
        _db.BodyEvaluations.Where(e => e.UserId == userId).OrderByDescending(e => e.Date);

    private static Sex? NormalizeSex(string? sex)
    {
        if (string.IsNullOrWhiteSpace(sex))
        {
            return null;
        }

        return Enum.TryParse<Sex>(sex.Trim(), ignoreCase: true, out var normalizedSex)
            ? normalizedSex
            : null;
    }

    // Converte a entidade do banco no DTO que a API devolve
    private static UserResponse ToResponse(User user, decimal? weight) => new()
    {
        Id = user.Id,
        Name = user.Name,
        Email = user.Email!,
        BirthDate = user.BirthDate,
        Age = AgeCalculator.FromBirthDate(user.BirthDate),
        Sex = user.Sex?.ToString().ToLowerInvariant(),
        HeightM = user.HeightM,
        WeightKg = weight,
        CanEditContactEmail = true,
        ContactEmail = user.GetContactEmail(),
        FitnessGoal = user.FitnessGoal,
        OnboardingCompleted = user.HasCompleteOnboarding(weight, DateOnly.FromDateTime(DateTime.Today)),
        ProfileComplete = User.HasRequiredProfile(user.BirthDate, user.Sex, user.HeightM, DateOnly.FromDateTime(DateTime.Today)),
        CreatedAt = user.CreatedAt
    };
}
