namespace FitnessAnalytics.Server.Dtos.Workouts;

public class LastSetResponse
{
    public int? SetNumber { get; set; }
    public decimal? WeightKg { get; set; }
    public int? Reps { get; set; }
}