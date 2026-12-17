using FitnessAnalytics.Server.Data;
using FitnessAnalytics.Server.Dtos.MealLogs;
using FitnessAnalytics.Server.Exceptions;
using FitnessAnalytics.Server.Models;
using Microsoft.EntityFrameworkCore;
using Npgsql;

namespace FitnessAnalytics.Server.Services;

public class MealLogService : IMealLogService
{
    // Se o nome do seu DbContext for outro, ajuste aqui.
    private readonly ApiContext _db;
    private readonly ICurrentUserService _currentUser;

    public MealLogService(ApiContext db, ICurrentUserService currentUser)
    {
        _db = db;
        _currentUser = currentUser;
    }

    public async Task<MealCompletionResponse> CompleteAsync(int mealId, CancellationToken ct)
    {
        var userId = await _currentUser.GetUserIdAsync(ct);
        await EnsureMealBelongsToUserAsync(mealId, userId, ct);

        var today = FitnessCalendar.Today();

        // Já estava marcada: devolve o registro existente (duplo clique não é erro)
        var existing = await FindLogAsync(mealId, today, ct);
        if (existing is not null)
        {
            return ToResponse(existing);
        }

        var log = new MealLog
        {
            MealId = mealId,
            Date = today,
            CompletedAt = DateTime.UtcNow
        };

        _db.MealLogs.Add(log);

        try
        {
            await _db.SaveChangesAsync(ct);
        }
        catch (DbUpdateException ex)
            when (ex.InnerException is PostgresException { SqlState: PostgresErrorCodes.UniqueViolation })
        {
            // Dois pedidos simultâneos: o outro já registrou, então é sucesso
            _db.Entry(log).State = EntityState.Detached;

            var saved = await FindLogAsync(mealId, today, ct)
                ?? throw new ConflictException("Não foi possível registrar a refeição. Tente novamente.");

            return ToResponse(saved);
        }

        return ToResponse(log);
    }

    public async Task UndoAsync(int mealId, CancellationToken ct)
    {
        var userId = await _currentUser.GetUserIdAsync(ct);
        await EnsureMealBelongsToUserAsync(mealId, userId, ct);

        var today = FitnessCalendar.Today();

        // Apaga o registro de hoje, se existir. Se não existir, não há o que fazer.
        await _db.MealLogs
            .Where(l => l.MealId == mealId && l.Date == today)
            .ExecuteDeleteAsync(ct);
    }
    public async Task<MealAdherenceResponse> GetAdherenceAsync(int days, CancellationToken ct, bool currentWeek = false)
    {
        var userId = await _currentUser.GetUserIdAsync(ct);

        var today = FitnessCalendar.Today();
        var from = currentWeek ? today.AddDays(-((int)today.DayOfWeek + 6) % 7) : today.AddDays(-(days - 1));
        if (currentWeek) days = 7;
        var to = from.AddDays(days - 1);

        // Refeições da dieta ativa: definem o "planejado" de cada dia
        var mealIds = await _db.Meals
            .AsNoTracking()
            .Where(m => m.Diet.UserId == userId && m.Diet.IsActive)
            .Select(m => m.Id)
            .ToListAsync(ct);

        if (mealIds.Count == 0)
        {
            return new MealAdherenceResponse { Days = days, From = from, To = to };
        }

        // Quantas refeições foram concluídas em cada data do período
        var counts = await _db.MealLogs
            .AsNoTracking()
            .Where(l => mealIds.Contains(l.MealId) && l.Date >= from && l.Date <= today)
            .GroupBy(l => l.Date)
            .Select(g => new { Date = g.Key, Count = g.Count() })
            .ToListAsync(ct);

        var completedByDate = counts.ToDictionary(c => c.Date, c => c.Count);

        // Um item por dia, inclusive os sem registro (ficam com 0)
        var daily = Enumerable.Range(0, days)
            .Select(i =>
            {
                var date = from.AddDays(i);

                return new MealAdherenceDay
                {
                    Date = date,
                    Planned = mealIds.Count,
                    Completed = completedByDate.GetValueOrDefault(date),
                    IsToday = date == today
                };
            })
            .ToList();

        // O dia de hoje entra na adesão assim que todas as refeições são concluídas.
        var eligibleDays = daily.Where(d => d.Date < today || (d.IsToday && d.IsCompleted)).ToList();
        var planned = eligibleDays.Sum(d => d.Planned);
        var completed = eligibleDays.Sum(d => d.Completed);
        var completedDays = eligibleDays.Count(d => d.IsCompleted);

        return new MealAdherenceResponse
        {
            Days = days,
            From = from,
            To = to,
            MealsPerDay = mealIds.Count,
            Daily = daily,
            Summary = new MealAdherenceSummary
            {
                Planned = planned,
                Completed = completed,
                Pending = planned - completed,
                EligibleDays = eligibleDays.Count,
                CompletedDays = completedDays,
                Percent = eligibleDays.Count == 0
                    ? null
                    : (int)Math.Round(completedDays * 100.0 / eligibleDays.Count, MidpointRounding.AwayFromZero)
            }
        };
    }

    // ---------------------------------------------------------------
    // Métodos auxiliares
    // ---------------------------------------------------------------

    // O meal_logs não tem user_id: o dono vem de refeição -> dieta -> usuário.
    // Refeição inexistente, de outra pessoa ou de dieta inativa dão o mesmo 404.
    private async Task EnsureMealBelongsToUserAsync(int mealId, int userId, CancellationToken ct)
    {
        var belongs = await _db.Meals
            .AsNoTracking()
            .AnyAsync(m => m.Id == mealId
                           && m.Diet.UserId == userId
                           && m.Diet.IsActive,
                ct);

        if (!belongs)
        {
            throw new NotFoundException("Refeição não encontrada na sua dieta ativa.");
        }
    }

    private Task<MealLog?> FindLogAsync(int mealId, DateOnly date, CancellationToken ct) =>
        _db.MealLogs
            .AsNoTracking()
            .FirstOrDefaultAsync(l => l.MealId == mealId && l.Date == date, ct);

    private static MealCompletionResponse ToResponse(MealLog log) => new()
    {
        MealId = log.MealId,
        Date = log.Date,
        CompletedAt = log.CompletedAt
    };
}
