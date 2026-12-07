
namespace FitnessAnalytics.Server.Dtos.WorkoutSessions.Adherence;

public class WorkoutAdherenceResponse
{
    public DateOnly StartDate { get; set; }

    public DateOnly EndDate { get; set; }

    public int TotalPlannedSets { get; set; }

    public int TotalCompletedSets { get; set; }

    public int TotalDays { get; set; }

    public int CompletedDays { get; set; }

    public decimal AdherencePercentage { get; set; }

    public List<WorkoutAdherenceDayResponse> Days { get; set; } = new();
}
