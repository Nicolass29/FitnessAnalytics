namespace FitnessAnalytics.Server.Dtos.Workouts.Import;

public class WorkoutImportPreviewResponse
{
    public bool IsValid { get; set; }

    public int TotalWorkouts { get; set; }

    public int TotalExercises { get; set; }

    public int TotalErrors { get; set; }

    public List<WorkoutImportPreviewItem> Workouts { get; set; } = new();

    public List<WorkoutImportError> Errors { get; set; } = new();
    public int? WorkoutId { get; set; }

    public int? CurrentVersionId { get; set; }

    public int? CurrentVersionNumber { get; set; }

    public int? NextVersionNumber { get; set; }

    public string Action { get; set; } = string.Empty;
}