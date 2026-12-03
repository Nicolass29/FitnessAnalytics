using FitnessAnalytics.Server.Dtos.Workouts;

namespace FitnessAnalytics.Server.Services;

public interface IWorkoutService
{
    // Treinos ativos do usuário atual, com exercícios e metas.
    // Lista vazia se o usuário ainda não tiver treinos.
    Task<IReadOnlyList<WorkoutResponse>> GetAllAsync(CancellationToken ct);
}