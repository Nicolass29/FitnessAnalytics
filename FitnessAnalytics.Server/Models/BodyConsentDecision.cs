namespace FitnessAnalytics.Server.Models;

public sealed class BodyConsentDecision
{
    public long Id { get; set; }
    public int UserId { get; set; }
    public required string Version { get; set; }
    public bool Granted { get; set; }
    public DateTime RecordedAt { get; set; }
}
