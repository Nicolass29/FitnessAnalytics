using FitnessAnalytics.Server.Data;
using FitnessAnalytics.Server.Dtos.WorkoutSessions;
using FitnessAnalytics.Server.Dtos.WorkoutSessions.Adherence;
using FitnessAnalytics.Server.Exceptions;
using FitnessAnalytics.Server.Models;
using Microsoft.EntityFrameworkCore;
using System.Data;

namespace FitnessAnalytics.Server.Services;

public class WorkoutSessionService : IWorkoutSessionService
{
    private const int WorkoutSessionLockScope = 53821;
    private static readonly TimeZoneInfo WorkoutTimeZone = TimeZoneInfo.FindSystemTimeZoneById("America/Sao_Paulo");

    private readonly ApiContext _db;
    private readonly ICurrentUserService _currentUser;

    public WorkoutSessionService(
        ApiContext db,
        ICurrentUserService currentUser)
    {
        _db = db;
        _currentUser = currentUser;
    }

    public async Task<WorkoutSessionResponse> CreateAsync(
        WorkoutSessionRequest request,
        CancellationToken ct)
    {
        var userId = await _currentUser.GetUserIdAsync(ct);

        // Serializa as gravações do usuário sem alterar a tabela que contém as sessões antigas.
        await using var transaction = await _db.Database.BeginTransactionAsync(IsolationLevel.ReadCommitted, ct);
        await _db.Database.ExecuteSqlInterpolatedAsync(
            $"SELECT pg_advisory_xact_lock({WorkoutSessionLockScope}, {userId})", ct);

        var date = Today();
        if (request.Date != default && request.Date != date)
            throw new ConflictException("A data do treino mudou. Atualize o treino do dia para continuar.");

        var workoutVersion = await _db.WorkoutVersions
            .AsNoTracking()
            .Include(v => v.Workout)
            .Include(v => v.Exercises)
                .ThenInclude(e => e.Exercise)
            .FirstOrDefaultAsync(
                v => v.Id == request.WorkoutVersionId && v.Workout.UserId == userId,
                ct);

        if (workoutVersion == null || (request.WorkoutId != 0 && request.WorkoutId != workoutVersion.WorkoutId))
            throw new NotFoundException("Versão do treino não encontrada.");

        var (schedule, _) = await ReadScheduleAsync(userId, date, ct);
        if (schedule.Today?.IsCompleted == true)
            throw new ConflictException("O treino de hoje já foi concluído. O próximo fica disponível amanhã.");
        if (schedule.Available is null)
            throw new ConflictException("Nenhum treino está disponível para registro hoje.");
        if (schedule.Available.Id != workoutVersion.WorkoutId)
            throw new ConflictException($"O treino disponível hoje é {schedule.Available.Name}.");
        if (!workoutVersion.IsCurrent)
            throw new ConflictException("O plano foi atualizado. Recarregue o treino do dia.");

        if (workoutVersion.Exercises.Count == 0)
            throw new ArgumentException(
                "Esta versão do treino não possui exercícios cadastrados.");

        if (request.Sets == null || request.Sets.Count == 0)
            throw new ArgumentException(
                "Registre pelo menos uma atividade para finalizar o treino.");

        // Organiza os exercícios do treino pelo ID.
        var workoutExercises = workoutVersion.Exercises
            .ToDictionary(e => e.ExerciseId);

        // Valida cada registro recebido.
        foreach (var set in request.Sets)
        {
            if (!workoutExercises.TryGetValue(
                set.ExerciseId, out var workoutExercise))
            {
                throw new ArgumentException(
                    $"O exercício {set.ExerciseId} não pertence a este treino.");
            }

            var exerciseType = workoutExercise.Exercise.Type;

            if (exerciseType.Equals(
                "Strength", StringComparison.OrdinalIgnoreCase))
            {
                // Validações de musculação.
                if (!set.SetNumber.HasValue || set.SetNumber <= 0)
                    throw new ArgumentException(
                        "O número da série deve ser maior que zero.");

                if (!set.WeightKg.HasValue || set.WeightKg < 0)
                    throw new ArgumentException(
                        "Informe uma carga válida. Ela não pode ser negativa.");

                if (!set.Reps.HasValue || set.Reps <= 0)
                    throw new ArgumentException(
                        "O número de repetições deve ser maior que zero.");

                // Impede o envio de dados de cardio em exercícios de musculação.
                if (set.DurationSeconds.HasValue ||
                    set.DistanceKm.HasValue ||
                    set.AverageSpeedKmh.HasValue ||
                    set.InclinePercent.HasValue)
                {
                    throw new ArgumentException(
                        "Exercícios de musculação não devem receber dados de cardio.");
                }
            }
            else if (exerciseType.Equals(
                "Cardio", StringComparison.OrdinalIgnoreCase))
            {
                // Validações de cardio.
                if (!set.DurationSeconds.HasValue ||
                    set.DurationSeconds <= 0)
                {
                    throw new ArgumentException(
                        "A duração do cardio deve ser maior que zero.");
                }

                if (set.DistanceKm < 0 ||
                    set.AverageSpeedKmh < 0 ||
                    set.InclinePercent < 0)
                {
                    throw new ArgumentException(
                        "Os valores de distância, velocidade e inclinação não podem ser negativos.");
                }

                // Impede o envio de dados de musculação em exercícios de cardio.
                if (set.SetNumber.HasValue ||
                    set.WeightKg.HasValue ||
                    set.Reps.HasValue)
                {
                    throw new ArgumentException(
                        "Exercícios de cardio não devem receber dados de musculação.");
                }
            }
            else
            {
                throw new ArgumentException(
                    $"Tipo de exercício inválido: {exerciseType}.");
            }
        }

        // Não permite séries duplicadas na musculação.
        var duplicatedSets = request.Sets
            .Where(s => s.SetNumber.HasValue)
            .GroupBy(s => new { s.ExerciseId, s.SetNumber })
            .Any(g => g.Count() > 1);

        if (duplicatedSets)
            throw new ArgumentException(
                "Existem números de séries duplicados para o mesmo exercício.");

        // Permite apenas um registro de cardio por exercício na sessão.
        var duplicatedCardio = request.Sets
            .Where(s => !s.SetNumber.HasValue)
            .GroupBy(s => s.ExerciseId)
            .Any(g => g.Count() > 1);

        if (duplicatedCardio)
            throw new ArgumentException(
                "Existe mais de um registro de cardio para o mesmo exercício.");

        // Um registro parcial é atualizado na mesma sessão.
        var session = schedule.Today is { } partial
            ? await _db.WorkoutSessions.Include(s => s.Sets).SingleAsync(s => s.Id == partial.Id, ct)
            : new WorkoutSession { UserId = userId, WorkoutId = workoutVersion.WorkoutId, Date = date };

        if (schedule.Today is null)
        {
            _db.WorkoutSessions.Add(session);
        }
        else
        {
            _db.SetLogs.RemoveRange(session.Sets);
            session.Sets.Clear();
        }

        session.WorkoutVersionId = workoutVersion.Id;
        var registeredExercises = request.Sets.Select(set => set.ExerciseId).ToHashSet();
        session.FinishedAt = registeredExercises.Count == workoutExercises.Count ? DateTime.UtcNow : null;

        // Associa os registros à sessão.
        foreach (var set in request.Sets)
        {
            session.Sets.Add(new SetLog
            {
                ExerciseId = set.ExerciseId,

                // Musculação
                SetNumber = set.SetNumber,
                WeightKg = set.WeightKg,
                Reps = set.Reps,

                // Cardio
                DurationSeconds = set.DurationSeconds,
                DistanceKm = set.DistanceKm,
                AverageSpeedKmh = set.AverageSpeedKmh,
                InclinePercent = set.InclinePercent
            });
        }

        await _db.SaveChangesAsync(ct);
        await transaction.CommitAsync(ct);

        return new WorkoutSessionResponse
        {
            Id = session.Id,
            WorkoutId = session.WorkoutId,
            WorkoutVersionId = workoutVersion.Id,
            VersionNumber = workoutVersion.VersionNumber,
            Date = session.Date,
            FinishedAt = session.FinishedAt,
            TotalSets = session.Sets.Count
        };
    }


    public async Task<WorkoutScheduleResponse> GetScheduleAsync(CancellationToken ct)
    {
        var userId = await _currentUser.GetUserIdAsync(ct);
        var date = Today();
        await using var transaction = await _db.Database.BeginTransactionAsync(IsolationLevel.RepeatableRead, ct);
        var (schedule, plan) = await ReadScheduleAsync(userId, date, ct);

        var sets = new List<SetLogRequest>();
        if (schedule.Today is { IsCompleted: false } partial)
        {
            sets = await _db.SetLogs.AsNoTracking()
                .Where(set => set.SessionId == partial.Id)
                .OrderBy(set => set.SetNumber)
                .Select(set => new SetLogRequest
                {
                    ExerciseId = set.ExerciseId,
                    SetNumber = set.SetNumber,
                    WeightKg = set.WeightKg,
                    Reps = set.Reps,
                    DurationSeconds = set.DurationSeconds,
                    DistanceKm = set.DistanceKm,
                    AverageSpeedKmh = set.AverageSpeedKmh,
                    InclinePercent = set.InclinePercent,
                }).ToListAsync(ct);
        }

        await transaction.CommitAsync(ct);
        return new WorkoutScheduleResponse(
            date,
            schedule.Available?.Id,
            schedule.Today?.Name,
            schedule.Today?.IsCompleted == true,
            plan.Select(workout => new WorkoutScheduleItem(
                workout.Id, workout.Name, schedule.CompletedIds.Contains(workout.Id))).ToList(),
            sets);
    }

    private async Task<(WorkoutSchedule Schedule, List<WorkoutPlanEntry> Plan)> ReadScheduleAsync(
        int userId, DateOnly date, CancellationToken ct)
    {
        var plan = await _db.Workouts.AsNoTracking()
            .Where(w => w.UserId == userId && w.IsActive && w.Versions.Any(v => v.IsCurrent && v.Exercises.Any()))
            .OrderBy(w => w.Name)
            .ThenBy(w => w.Id)
            .Select(w => new WorkoutPlanEntry(w.Id, w.Name))
            .ToListAsync(ct);
        var history = await ReadHistory(userId, DateOnly.MinValue, date).ToListAsync(ct);
        return (new WorkoutSchedule(plan, history, date), plan);
    }

    public async Task<WorkoutAdherenceResponse> GetAdherenceAsync(
        DateOnly startDate,
        DateOnly endDate,
        CancellationToken ct)
    {
        var userId = await _currentUser.GetUserIdAsync(ct);

        if (startDate > endDate)
            throw new ArgumentException(
                "A data inicial não pode ser maior que a data final.");

        var history = await ReadHistory(userId, startDate, endDate).ToListAsync(ct);
        var dailyData = WorkoutSchedule.SelectDailyRecords(history)
            .Select(day => new WorkoutAdherenceDayResponse
            {
                Date = day.Date,
                PlannedSets = day.PlannedSets,
                CompletedSets = day.CompletedSets,
                IsCompleted = day.IsCompleted,
                CompletedWorkouts = day.IsCompleted ? [day.Name] : [],
                AdherencePercentage = day.IsCompleted ? 100 : 0
            })
            .ToList();

        var totalDays = endDate.DayNumber - startDate.DayNumber + 1;
        var completedDays = dailyData.Count(d => d.IsCompleted);

        return new WorkoutAdherenceResponse
        {
            StartDate = startDate,
            EndDate = endDate,

            TotalPlannedSets = dailyData.Sum(d => d.PlannedSets),
            TotalCompletedSets = dailyData.Sum(d => d.CompletedSets),
            TotalDays = totalDays,
            CompletedDays = completedDays,
            AdherencePercentage = Math.Round((decimal)completedDays / totalDays * 100, 2),

            Days = dailyData
        };
    }

    private IQueryable<RecordedWorkout> ReadHistory(int userId, DateOnly startDate, DateOnly endDate) =>
        _db.WorkoutSessions.AsNoTracking()
            .Where(s => s.UserId == userId && s.Date >= startDate && s.Date <= endDate && s.Sets.Any())
            .Select(s => new RecordedWorkout(
                s.Id, s.WorkoutId, s.Workout.Name, s.Date, s.FinishedAt,
                s.FinishedAt != null && (s.WorkoutVersion != null
                    ? s.WorkoutVersion.Exercises.Any() && s.WorkoutVersion.Exercises.All(e => s.Sets.Any(set => set.ExerciseId == e.ExerciseId))
                    : s.Workout.Exercises.Any() && s.Workout.Exercises.All(e => s.Sets.Any(set => set.ExerciseId == e.ExerciseId))),
                s.WorkoutVersion != null
                    ? s.WorkoutVersion.Exercises.Sum(e => e.Exercise.Type.ToLower() == "cardio" ? 1 : e.TargetSets)
                    : s.Workout.Exercises.Sum(e => e.Exercise.Type.ToLower() == "cardio" ? 1 : e.TargetSets),
                s.Sets.Count));

    private static DateOnly Today() =>
        DateOnly.FromDateTime(TimeZoneInfo.ConvertTimeFromUtc(DateTime.UtcNow, WorkoutTimeZone));
}
