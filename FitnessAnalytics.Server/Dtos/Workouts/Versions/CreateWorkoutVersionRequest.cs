namespace FitnessAnalytics.Server.Dtos.Workouts.Versions;

public class CreateWorkoutVersionRequest
{
    public List<CreateWorkoutVersionExerciseRequest> Exercises { get; set; } = new();
}

public class CreateWorkoutVersionExerciseRequest
{
    public int ExerciseId { get; set; }

    public int TargetSets { get; set; }

    public string TargetReps { get; set; } = string.Empty;

    public int RestSeconds { get; set; }

    public int SortOrder { get; set; }

    // Campos específicos para cardio
    public int? TargetDurationSeconds { get; set; }

    public decimal? TargetDistanceKm { get; set; }

    public decimal? TargetSpeedKmh { get; set; }

    public decimal? TargetInclinePercent { get; set; }
}