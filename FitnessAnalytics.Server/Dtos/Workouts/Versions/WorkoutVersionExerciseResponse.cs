namespace FitnessAnalytics.Server.Dtos.Workouts.Versions;

public class WorkoutVersionExerciseResponse
{
    public int Id { get; set; }

    public int ExerciseId { get; set; }

    public string ExerciseName { get; set; } = string.Empty;

    public string? MuscleGroup { get; set; }

    public string Type { get; set; } = string.Empty;

    public int TargetSets { get; set; }

    public string TargetReps { get; set; } = string.Empty;

    public int RestSeconds { get; set; }

    public int SortOrder { get; set; }

    public int? TargetDurationSeconds { get; set; }

    public decimal? TargetDistanceKm { get; set; }

    public decimal? TargetSpeedKmh { get; set; }

    public decimal? TargetInclinePercent { get; set; }
}