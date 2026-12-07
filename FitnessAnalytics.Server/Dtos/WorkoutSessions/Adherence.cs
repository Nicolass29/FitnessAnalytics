
namespace FitnessAnalytics.Server.Dtos.WorkoutSessions.Adherence;

public class WorkoutAdherenceDayResponse
{
    public DateOnly Date { get; set; }

    public int PlannedSets { get; set; }

    public int CompletedSets { get; set; }

    public bool IsCompleted { get; set; }

    public List<string> CompletedWorkouts { get; set; } = new();

    public decimal AdherencePercentage { get; set; }
}
