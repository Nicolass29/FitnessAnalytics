namespace FitnessAnalytics.Server.Dtos.WorkoutSessions;

public class WorkoutSessionRequest
{
    public int WorkoutId { get; set; }
    public DateOnly Date { get; set; }
    public DateTime? FinishedAt { get; set; }

    public List<SetLogRequest> Sets { get; set; } = new();
    public int WorkoutVersionId { get; set; }
}