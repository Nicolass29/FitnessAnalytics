namespace FitnessAnalytics.Server.Dtos.Workouts.Versions;

public class WorkoutVersionResponse
{
    public int Id { get; set; }

    public int WorkoutId { get; set; }

    public string WorkoutName { get; set; } = string.Empty;

    public int VersionNumber { get; set; }

    public bool IsCurrent { get; set; }

    public DateTimeOffset CreatedAt { get; set; }

    public int TotalExercises { get; set; }

    public List<WorkoutVersionExerciseResponse> Exercises { get; set; } = new();
}