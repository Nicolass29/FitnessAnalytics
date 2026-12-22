using System.ComponentModel.DataAnnotations;

namespace FitnessAnalytics.Server.Authentication;

public sealed class PilotAccess
{
    private readonly HashSet<string> _allowedEmails;

    public PilotAccess(IConfiguration configuration)
    {
        Enabled = configuration.GetValue<bool>("Pilot:Enabled");
        _allowedEmails = configuration.GetSection("Pilot:AllowedEmails").GetChildren()
            .Select(entry => entry.Value?.Trim() ?? "")
            .ToHashSet(StringComparer.OrdinalIgnoreCase);

        if (!Enabled) return;

        var validator = new EmailAddressAttribute();
        if (_allowedEmails.Count == 0 ||
            _allowedEmails.Any(email => email.Length is 0 or > 200 || !validator.IsValid(email)))
            throw new InvalidOperationException("Configure Pilot:AllowedEmails com os e-mails dos convidados.");

        if (!configuration.GetValue("Authentication:Google:Enabled", true) ||
            string.IsNullOrWhiteSpace(configuration["Authentication:Google:ClientId"]) ||
            string.IsNullOrWhiteSpace(configuration["Authentication:Google:ClientSecret"]))
            throw new InvalidOperationException("Configure o login com Google para ativar Pilot:Enabled.");
    }

    public bool Enabled { get; }

    public bool Allows(string? email) => !Enabled || (email is not null && _allowedEmails.Contains(email));

    public bool AllowsGoogleSignIn(string email, string? hostedDomain) =>
        !Enabled || (Allows(email) &&
            (email.EndsWith("@gmail.com", StringComparison.OrdinalIgnoreCase) || !string.IsNullOrWhiteSpace(hostedDomain)));
}
