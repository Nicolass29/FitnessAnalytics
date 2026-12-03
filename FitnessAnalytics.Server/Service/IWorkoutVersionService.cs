using FitnessAnalytics.Server.Dtos.Workouts.Versions;

namespace FitnessAnalytics.Server.Services;

public interface IWorkoutVersionService
{
    Task<IReadOnlyList<WorkoutVersionResponse>> GetAllAsync(
        int workoutId,
        CancellationToken ct);

    Task<WorkoutVersionResponse?> GetByIdAsync(
        int workoutId,
        int versionId,
        CancellationToken ct);

    Task<WorkoutVersionResponse?> GetCurrentAsync(
        int workoutId,
        CancellationToken ct);

    Task<WorkoutVersionResponse?> CreateAsync(
        int workoutId,
        CreateWorkoutVersionRequest request,
        CancellationToken ct);
}