using FitnessAnalytics.Server.Dtos.Workouts.Import;

namespace FitnessAnalytics.Server.Services;

public interface IWorkoutImportService
{
    Task<WorkoutImportPreviewResponse> PreviewAsync(
        Stream fileStream,
        CancellationToken ct);

    Task<WorkoutImportResultResponse> ImportAsync(
    Stream fileStream,
    CancellationToken ct);
}