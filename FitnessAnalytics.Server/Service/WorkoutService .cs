using FitnessAnalytics.Server.Data;
using FitnessAnalytics.Server.Dtos.Workouts;
using Microsoft.EntityFrameworkCore;

namespace FitnessAnalytics.Server.Services;

public class WorkoutService : IWorkoutService
{
    // Se o nome do seu DbContext for outro, ajuste aqui.
    private readonly ApiContext _db;
    private readonly ICurrentUserService _currentUser;

    public WorkoutService(ApiContext db, ICurrentUserService currentUser)
    {
        _db = db;
        _currentUser = currentUser;
    }

    public async Task<IReadOnlyList<WorkoutResponse>> GetAllAsync(
     CancellationToken ct)
    {
        var userId = await _currentUser.GetUserIdAsync(ct);

        // Busca os treinos ativos do usuário.
        var workouts = await _db.Workouts
    .AsNoTracking()
    .Where(w => w.UserId == userId
                && w.IsActive
                && w.Versions.Any(v => v.IsCurrent))
    .OrderBy(w => w.Name)
    .Select(w => new WorkoutResponse
    {
        Id = w.Id,
        Name = w.Name,
        Focus = w.Focus,
        CreatedAt = w.CreatedAt,

        VersionId = w.Versions.Where(v => v.IsCurrent).Select(v => v.Id).First(),
        VersionNumber = w.Versions.Where(v => v.IsCurrent).Select(v => v.VersionNumber).First(),
        VersionCreatedAt = w.Versions.Where(v => v.IsCurrent).Select(v => v.CreatedAt).First(),

        Exercises = w.Versions
            .Where(v => v.IsCurrent)
            .SelectMany(v => v.Exercises)
            .OrderBy(we => we.SortOrder)
            .Select(we => new WorkoutExerciseResponse
            {
                Id = we.Id,
                ExerciseId = we.ExerciseId,
                Name = we.Exercise.Name,
                MuscleGroup = we.Exercise.MuscleGroup,
                Type = we.Exercise.Type,
                TargetSets = we.TargetSets,
                TargetReps = we.TargetReps,
                RestSeconds = we.RestSeconds,
                TargetDurationSeconds = we.TargetDurationSeconds,
                TargetDistanceKm = we.TargetDistanceKm,
                TargetSpeedKmh = we.TargetSpeedKmh,
                TargetInclinePercent = we.TargetInclinePercent
            })
            .ToList()
    })
    .ToListAsync(ct);

        // Reúne os IDs dos exercícios dos treinos encontrados.
        var exerciseIds = workouts
            .SelectMany(w => w.Exercises)
            .Select(e => e.ExerciseId)
            .Distinct()
            .ToList();

        if (exerciseIds.Count == 0)
            return workouts;

        // Busca o histórico de séries desses exercícios,
        // considerando somente sessões do usuário atual.
        var today = WorkoutSchedule.TodayDate();
        var history = await _db.SetLogs
            .AsNoTracking()
            .Where(s =>
                exerciseIds.Contains(s.ExerciseId) &&
                s.Session.UserId == userId &&
                s.Session.Date < today &&
                s.SetNumber.HasValue &&
                s.WeightKg.HasValue &&
                s.Reps.HasValue)
            .Select(s => new
            {
                s.ExerciseId,
                s.SessionId,
                s.Session.Date,
                s.Session.FinishedAt,
                s.SetNumber,
                s.WeightKg,
                s.Reps
            })
            .ToListAsync(ct);

        // Agrupa as séries por exercício.
        var lastSetsByExercise = history
            .GroupBy(s => s.ExerciseId)
            .ToDictionary(
                group => group.Key,
                group =>
                {
                    // Identifica a sessão mais recente daquele exercício.
                    var lastSessionId = group
    .OrderByDescending(s => s.Date)
    .ThenByDescending(s => s.FinishedAt)
    .ThenByDescending(s => s.SessionId)
    .First()
    .SessionId;

                    var lastSessionSets = group
                        .Where(s => s.SessionId == lastSessionId)
                        .OrderBy(s => s.SetNumber)
                        .ToList();

                    return new
                    {
                        Date = lastSessionSets.First().Date,
                        Sets = lastSessionSets.Select(s => new LastSetResponse
                        {
                            SetNumber = s.SetNumber!.Value,
                            WeightKg = s.WeightKg!.Value,
                            Reps = s.Reps!.Value
                        }).ToList()
                    };
                });

        // Preenche a referência de carga em cada exercício.
        foreach (var workout in workouts)
        {
            foreach (var exercise in workout.Exercises)
            {
                if (lastSetsByExercise.TryGetValue(
                    exercise.ExerciseId, out var lastExecution))
                {
                    exercise.LastPerformedAt = lastExecution.Date;
                    exercise.LastSets = lastExecution.Sets;
                }
            }
        }

        return workouts;
    }


}
