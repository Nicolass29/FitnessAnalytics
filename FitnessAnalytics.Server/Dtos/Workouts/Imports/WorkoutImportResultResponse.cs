
namespace FitnessAnalytics.Server.Dtos.Workouts.Import;

public class WorkoutImportResultResponse
{
    public bool IsValid { get; set; }

    public string Message { get; set; } = string.Empty;

    public int TotalWorkouts { get; set; }

    public int TotalExercises { get; set; }

    public List<WorkoutImportError> Errors { get; set; } = new();
    public int ImportedWorkouts { get; set; }
    public int ImportedExercises { get; set; }

    public int IgnoredWorkouts { get; set; }

    public List<string> IgnoredWorkoutNames { get; set; } = new();
}
