namespace FitnessAnalytics.Server.Dtos.Workouts.Import;

public class WorkoutImportPreviewResponse
{
    public bool IsValid { get; set; }

    public int TotalWorkouts { get; set; }

    public int TotalExercises { get; set; }

    public int TotalErrors { get; set; }

    public List<WorkoutImportPreviewItem> Workouts { get; set; } = new();

    public List<WorkoutImportError> Errors { get; set; } = new();
}