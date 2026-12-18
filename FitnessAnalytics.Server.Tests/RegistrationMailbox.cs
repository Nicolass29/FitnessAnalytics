using System.Collections.Concurrent;
using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using FitnessAnalytics.Server.Authentication;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.WebUtilities;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace FitnessAnalytics.Server.Tests;

internal sealed class RegistrationMailbox : HttpMessageHandler
{
    private readonly ConcurrentDictionary<string, string> _tokens = new(StringComparer.OrdinalIgnoreCase);

    public static void Configure(IWebHostBuilder host)
    {
        host.UseSetting("Email:ConfirmationOrigin", "https://fitness.example");
        host.UseSetting("Email:ResendApiKey", "fixture-only");
        host.UseSetting("Email:From", "ritmado@example.test");
        host.ConfigureServices(services =>
        {
            services.AddSingleton<RegistrationMailbox>();
            services.AddHttpClient<RegistrationEmail>().ConfigurePrimaryHttpMessageHandler(
                sp => sp.GetRequiredService<RegistrationMailbox>());
        });
    }

    public static async Task<string> RequestTokenAsync(IServiceProvider services, HttpClient client, string email)
    {
        using var response = await client.PostAsJsonAsync("/api/auth/register", new { email });
        Assert.Equal(HttpStatusCode.Accepted, response.StatusCode);
        Assert.Equal("", await response.Content.ReadAsStringAsync());
        return services.GetRequiredService<RegistrationMailbox>()._tokens[email.Trim()];
    }

    public static async Task CreateAccountAsync(IServiceProvider services, HttpClient client, string email, string name, string password)
    {
        var token = await RequestTokenAsync(services, client, email);
        using var response = await client.PostAsJsonAsync("/api/auth/register/complete", new { token, name, password, adultConfirmed = true });
        Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);
    }

    protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken ct)
    {
        Assert.Equal("https://api.resend.com/emails", request.RequestUri!.AbsoluteUri);
        Assert.Equal("Bearer", request.Headers.Authorization?.Scheme);
        var body = await request.Content!.ReadFromJsonAsync<JsonElement>(cancellationToken: ct);
        var link = new Uri(body.GetProperty("text").GetString()!.Split("\n\n").Last());
        Assert.Equal("/confirmar-email", link.AbsolutePath);
        _tokens[body.GetProperty("to")[0].GetString()!] = QueryHelpers.ParseQuery(link.Fragment[1..])["token"]!;
        return new HttpResponseMessage(HttpStatusCode.OK);
    }
}
