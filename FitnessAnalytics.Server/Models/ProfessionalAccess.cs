namespace FitnessAnalytics.Server.Models;

public enum ProfessionalScope
{
    Diet = 1,
    Workout = 2
}

public sealed class ProfessionalLink
{
    public Guid Id { get; set; }
    public int OwnerId { get; set; }
    public User Owner { get; set; } = null!;
    public int ProfessionalId { get; set; }
    public User Professional { get; set; } = null!;
    public ProfessionalScope Scope { get; set; }
    public DateTimeOffset CreatedAt { get; set; }
    public DateTimeOffset? AcceptedAt { get; set; }
    public DateTimeOffset? RevokedAt { get; set; }
}

public sealed class ProfessionalAudit
{
    public long Id { get; set; }
    public int OwnerId { get; set; }
    public int? ProfessionalId { get; set; }
    public User? Professional { get; set; }
    public ProfessionalScope Scope { get; set; }
    public DateTimeOffset CreatedAt { get; set; }
}