namespace FitnessAnalytics.Server.Dtos.WorkoutSessions;

public class SetLogRequest
{
    public int ExerciseId { get; set; }

    // Musculação
    public int? SetNumber { get; set; }

    public decimal? WeightKg { get; set; }

    public int? Reps { get; set; }

    // Cardio
    public int? DurationSeconds { get; set; }

    public decimal? DistanceKm { get; set; }

    public decimal? AverageSpeedKmh { get; set; }

    public decimal? InclinePercent { get; set; }
}