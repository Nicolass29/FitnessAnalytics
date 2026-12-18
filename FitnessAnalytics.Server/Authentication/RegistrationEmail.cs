using System.Net.Http.Headers;
using System.Security.Cryptography;
using System.Threading.RateLimiting;
using Microsoft.AspNetCore.DataProtection;

namespace FitnessAnalytics.Server.Authentication;

public sealed class RegistrationEmail(HttpClient client, IDataProtectionProvider protection, IConfiguration config,
    PartitionedRateLimiter<string> recipients)
{
    private readonly ITimeLimitedDataProtector _tokens = protection
        .CreateProtector("Ritmado.LocalRegistration.v1").ToTimeLimitedDataProtector();

    public async Task<bool> SendAsync(string email, CancellationToken ct)
    {
        var originSetting = config["Email:ConfirmationOrigin"] ?? config["Frontend:Origin"] ?? config["Hosting:PublicOrigin"];
        var apiKey = config["Email:ResendApiKey"];
        var sender = config["Email:From"];
        if (string.IsNullOrWhiteSpace(apiKey) || string.IsNullOrWhiteSpace(sender) ||
            !Uri.TryCreate(originSetting, UriKind.Absolute, out var origin) || origin.Scheme != Uri.UriSchemeHttps ||
            origin.PathAndQuery != "/" || origin.Fragment.Length != 0 || origin.UserInfo.Length != 0)
            return false;

        // O limite por destinatário também vale quando o endereço já tem conta.
        using var lease = recipients.AttemptAcquire(email);
        if (!lease.IsAcquired) return true;

        var token = _tokens.Protect(email, TimeSpan.FromMinutes(30));
        var link = origin.GetLeftPart(UriPartial.Authority) + "/confirmar-email#token=" + Uri.EscapeDataString(token);

        using var request = new HttpRequestMessage(HttpMethod.Post, "https://api.resend.com/emails");
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", apiKey);
        request.Content = JsonContent.Create(new
        {
            from = sender,
            to = new[] { email },
            subject = "Confirme seu e-mail no Ritmado",
            text = $"Se você solicitou um cadastro, abra o link para confirmar seu e-mail e escolher uma senha. O link expira em 30 minutos. Se não fez o pedido, ignore esta mensagem.\n\n{link}"
        });
        try
        {
            using var response = await client.SendAsync(request, HttpCompletionOption.ResponseHeadersRead, ct);
            return response.IsSuccessStatusCode;
        }
        catch (HttpRequestException)
        {
            return false;
        }
        catch (OperationCanceledException) when (!ct.IsCancellationRequested)
        {
            return false;
        }
    }

    public string? ReadEmail(string token)
    {
        try { return _tokens.Unprotect(token); }
        catch (CryptographicException) { return null; }
        catch (FormatException) { return null; }
    }
}
