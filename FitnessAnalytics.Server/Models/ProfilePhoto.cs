namespace FitnessAnalytics.Server.Models;

public sealed class ProfilePhoto
{
    public int UserId { get; set; }
    public Guid Version { get; set; }
    public required byte[] Content { get; set; }
    public required string ContentType { get; set; }

    public static string Url(Guid version) => $"/api/users/me/photo?v={version:N}";
}
