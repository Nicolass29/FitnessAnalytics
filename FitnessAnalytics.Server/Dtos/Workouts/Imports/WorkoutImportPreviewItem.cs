namespace FitnessAnalytics.Server.Dtos.Workouts.Import;

public class WorkoutImportPreviewItem
{
    public string Name { get; set; } = string.Empty;

    public string? Focus { get; set; }

    public int ExerciseCount { get; set; }

    public List<WorkoutExerciseImportItem> Exercises { get; set; } = new();
}