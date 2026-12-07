using FitnessAnalytics.Server.Data;
using FitnessAnalytics.Server.Dtos.WorkoutSessions;
using FitnessAnalytics.Server.Dtos.WorkoutSessions.Adherence;
using FitnessAnalytics.Server.Exceptions;
using FitnessAnalytics.Server.Models;
using Microsoft.EntityFrameworkCore;

namespace FitnessAnalytics.Server.Services;

public class WorkoutSessionService : IWorkoutSessionService
{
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

        // Busca o treino e seus exercícios, incluindo o tipo de cada exercício.
        var workoutVersion = await _db.WorkoutVersions
    .AsNoTracking()
    .Include(v => v.Workout)
    .Include(v => v.Exercises)
        .ThenInclude(e => e.Exercise)
    .FirstOrDefaultAsync(
        v => v.Id == request.WorkoutVersionId
          && v.Workout.UserId == userId
          && v.Workout.IsActive,
        ct);

        if (workoutVersion == null || (request.WorkoutId != 0 && request.WorkoutId != workoutVersion.WorkoutId))
            throw new NotFoundException("Versão do treino não encontrada.");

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

        // Cria a sessão.
        var session = new WorkoutSession
        {
            UserId = userId,
            WorkoutId = workoutVersion.WorkoutId,
            WorkoutVersionId = workoutVersion.Id,
            Date = request.Date,
            FinishedAt = request.FinishedAt
        };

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

        _db.WorkoutSessions.Add(session);

        try
        {
            await _db.SaveChangesAsync(ct);
        }
        catch (DbUpdateException ex)
        {
            Console.WriteLine("ERRO PRINCIPAL:");
            Console.WriteLine(ex.Message);

            Console.WriteLine("ERRO INTERNO:");
            Console.WriteLine(ex.InnerException?.Message);

            throw;
        }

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


    public async Task<WorkoutAdherenceResponse> GetAdherenceAsync(
        DateOnly startDate,
        DateOnly endDate,
        CancellationToken ct)
    {
        var userId = await _currentUser.GetUserIdAsync(ct);

        if (startDate > endDate)
            throw new ArgumentException(
                "A data inicial não pode ser maior que a data final.");

        // Busca as sessões do usuário dentro do período,
        // incluindo a versão exata utilizada em cada sessão.
        var sessions = await _db.WorkoutSessions
            .AsNoTracking()
            .Where(s =>
                s.UserId == userId &&
                s.Date >= startDate &&
                s.Date <= endDate)
            .Include(s => s.WorkoutVersion)
                .ThenInclude(v => v!.Exercises)
                    .ThenInclude(e => e.Exercise)
            .Include(s => s.Workout)
                .ThenInclude(w => w.Exercises)
                    .ThenInclude(e => e.Exercise)
            .Include(s => s.Sets)
            .AsSplitQuery()
            .ToListAsync(ct);

        // A adesão usa a versão registrada e aceita qualquer número de séries por exercício.
        var dailyData = sessions
            .Select(s => new
            {
                s.Date,
                WorkoutName = s.Workout.Name,

                // Musculação conta pelas séries planejadas.
                // Cardio conta como uma atividade planejada.
                PlannedSets = s.WorkoutVersion is { } version
                    ? version.Exercises.Sum(e => CountPlannedActivities(e.Exercise.Type, e.TargetSets))
                    : s.Workout.Exercises.Sum(e => CountPlannedActivities(e.Exercise.Type, e.TargetSets)),

                // Cada registro concluído representa uma unidade.
                CompletedSets = s.Sets.Count,
                IsCompleted = IsSessionCompleted(s)
            })
            .GroupBy(s => s.Date)
            .Select(g =>
            {
                var planned = g.Sum(x => x.PlannedSets);
                var completed = g.Sum(x => x.CompletedSets);
                var completedWorkouts = g.Where(x => x.IsCompleted)
                    .Select(x => x.WorkoutName)
                    .Distinct(StringComparer.OrdinalIgnoreCase)
                    .OrderBy(name => name, StringComparer.OrdinalIgnoreCase)
                    .ToList();
                var isCompleted = completedWorkouts.Count > 0;

                return new WorkoutAdherenceDayResponse
                {
                    Date = g.Key,
                    PlannedSets = planned,
                    CompletedSets = completed,
                    IsCompleted = isCompleted,
                    CompletedWorkouts = completedWorkouts,
                    AdherencePercentage = isCompleted ? 100 : 0
                };
            })
            .OrderBy(d => d.Date)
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

    private static bool IsSessionCompleted(WorkoutSession session)
    {
        if (session.FinishedAt is null || session.Sets.Count == 0) return false;

        var completedExercises = session.Sets.Select(set => set.ExerciseId).ToHashSet();
        return session.WorkoutVersion is { } version
            ? version.Exercises.Count > 0 && version.Exercises.All(e => completedExercises.Contains(e.ExerciseId))
            : session.Workout.Exercises.Count > 0 && session.Workout.Exercises.All(e => completedExercises.Contains(e.ExerciseId));
    }

    private static int CountPlannedActivities(string type, int sets) =>
        type.Equals("Cardio", StringComparison.OrdinalIgnoreCase) ? 1 : sets;
}
