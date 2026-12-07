namespace FitnessAnalytics.Server.Dtos.Workouts.Import;

public class WorkoutImportPreviewItem
{
    public int? WorkoutId { get; set; }

    public string Name { get; set; } = string.Empty;

    public string? Focus { get; set; }

    public int? CurrentVersionId { get; set; }

    public int? CurrentVersionNumber { get; set; }

    public int? NextVersionNumber { get; set; }

    public string Action { get; set; } = string.Empty;

    public int ExerciseCount { get; set; }

    public List<WorkoutExerciseImportItem> Exercises { get; set; } = new();
}