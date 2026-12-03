namespace FitnessAnalytics.Server.Dtos.Workouts.Import;

public class WorkoutExerciseImportItem
{
    public int? ExerciseId { get; set; }

    public string ExerciseName { get; set; } = string.Empty;

    public bool WillBeCreated { get; set; }

    public int TargetSets { get; set; }

    public string TargetReps { get; set; } = string.Empty;

    public int RestSeconds { get; set; }

    public int SortOrder { get; set; }

    public int ExcelRow { get; set; }

    public string Type { get; set; } = "Strength";

    public int? TargetDurationSeconds { get; set; }

    public decimal? TargetDistanceKm { get; set; }

    public decimal? TargetSpeedKmh { get; set; }

    public decimal? TargetInclinePercent { get; set; }

}