using FitnessAnalytics.Server.Data;
using FitnessAnalytics.Server.Dtos.WorkoutSessions;
using FitnessAnalytics.Server.Dtos.WorkoutSessions.Adherence;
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

        if (workoutVersion == null)
            throw new InvalidOperationException(
                "Versão do treino não encontrada ou não pertence ao usuário.");

        if (workoutVersion.Exercises.Count == 0)
            throw new InvalidOperationException(
                "Esta versão do treino não possui exercícios cadastrados.");

        if (request.Sets == null || request.Sets.Count == 0)
            throw new InvalidOperationException(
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
                throw new InvalidOperationException(
                    $"O exercício {set.ExerciseId} não pertence a este treino.");
            }

            var exerciseType = workoutExercise.Exercise.Type;

            if (exerciseType.Equals(
                "Strength", StringComparison.OrdinalIgnoreCase))
            {
                // Validações de musculação.
                if (!set.SetNumber.HasValue || set.SetNumber <= 0)
                    throw new InvalidOperationException(
                        "O número da série deve ser maior que zero.");

                if (!set.WeightKg.HasValue || set.WeightKg < 0)
                    throw new InvalidOperationException(
                        "Informe uma carga válida. Ela não pode ser negativa.");

                if (!set.Reps.HasValue || set.Reps <= 0)
                    throw new InvalidOperationException(
                        "O número de repetições deve ser maior que zero.");

                // Impede o envio de dados de cardio em exercícios de musculação.
                if (set.DurationSeconds.HasValue ||
                    set.DistanceKm.HasValue ||
                    set.AverageSpeedKmh.HasValue ||
                    set.InclinePercent.HasValue)
                {
                    throw new InvalidOperationException(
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
                    throw new InvalidOperationException(
                        "A duração do cardio deve ser maior que zero.");
                }

                if (set.DistanceKm < 0 ||
                    set.AverageSpeedKmh < 0 ||
                    set.InclinePercent < 0)
                {
                    throw new InvalidOperationException(
                        "Os valores de distância, velocidade e inclinação não podem ser negativos.");
                }

                // Impede o envio de dados de musculação em exercícios de cardio.
                if (set.SetNumber.HasValue ||
                    set.WeightKg.HasValue ||
                    set.Reps.HasValue)
                {
                    throw new InvalidOperationException(
                        "Exercícios de cardio não devem receber dados de musculação.");
                }
            }
            else
            {
                throw new InvalidOperationException(
                    $"Tipo de exercício inválido: {exerciseType}.");
            }
        }

        // Não permite séries duplicadas na musculação.
        var duplicatedSets = request.Sets
            .Where(s => s.SetNumber.HasValue)
            .GroupBy(s => new { s.ExerciseId, s.SetNumber })
            .Any(g => g.Count() > 1);

        if (duplicatedSets)
            throw new InvalidOperationException(
                "Existem números de séries duplicados para o mesmo exercício.");

        // Permite apenas um registro de cardio por exercício na sessão.
        var duplicatedCardio = request.Sets
            .Where(s => !s.SetNumber.HasValue)
            .GroupBy(s => s.ExerciseId)
            .Any(g => g.Count() > 1);

        if (duplicatedCardio)
            throw new InvalidOperationException(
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
            .Include(s => s.Sets)
            .ToListAsync(ct);

        // Garante que todas as sessões tenham uma versão vinculada.
        if (sessions.Any(s => s.WorkoutVersion == null))
            throw new InvalidOperationException(
                "Existem sessões sem versão de treino vinculada. " +
                "Atualize o histórico antes de calcular a adesão.");

        // Calcula as atividades planejadas e concluídas por sessão.
        var dailyData = sessions
            .Select(s => new
            {
                s.Date,

                // Musculação conta pelas séries planejadas.
                // Cardio conta como uma atividade planejada.
                PlannedSets = s.WorkoutVersion!.Exercises.Sum(e =>
                    e.Exercise.Type == "Cardio"
                        ? 1
                        : e.TargetSets),

                // Cada registro concluído representa uma unidade.
                CompletedSets = s.Sets.Count
            })
            .GroupBy(s => s.Date)
            .Select(g =>
            {
                var planned = g.Sum(x => x.PlannedSets);
                var completed = g.Sum(x => x.CompletedSets);

                return new WorkoutAdherenceDayResponse
                {
                    Date = g.Key,
                    PlannedSets = planned,
                    CompletedSets = completed,

                    AdherencePercentage = planned > 0
                        ? Math.Round(
                            (decimal)completed / planned * 100, 2)
                        : 0
                };
            })
            .OrderBy(d => d.Date)
            .ToList();

        var totalPlanned = dailyData.Sum(d => d.PlannedSets);
        var totalCompleted = dailyData.Sum(d => d.CompletedSets);

        return new WorkoutAdherenceResponse
        {
            StartDate = startDate,
            EndDate = endDate,

            TotalPlannedSets = totalPlanned,
            TotalCompletedSets = totalCompleted,

            AdherencePercentage = totalPlanned > 0
                ? Math.Round(
                    (decimal)totalCompleted / totalPlanned * 100, 2)
                : 0,

            Days = dailyData
        };
    }


}