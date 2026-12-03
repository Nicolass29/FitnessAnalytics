
using FitnessAnalytics.Server.Dtos.Workouts;

namespace FitnessAnalytics.Server.Dtos.WorkoutSessions;

public class WorkoutSessionResponse
{
    public int Id { get; set; }

    public int WorkoutId { get; set; }
    public int WorkoutVersionId { get; set; }
    public int VersionNumber { get; set; }

    public DateOnly Date { get; set; }
    public DateTime? FinishedAt { get; set; }

    public int TotalSets { get; set; }

    public List<LastSetResponse> LastSets { get; set; } = new();

    public DateOnly? LastPerformedAt { get; set; }
}
