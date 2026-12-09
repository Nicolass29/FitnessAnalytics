using System.Net;
using System.Net.Http.Json;
using System.Security.Cryptography;
using System.Text;
using FitnessAnalytics.Server;
using FitnessAnalytics.Server.Data;
using Microsoft.AspNetCore.Authentication.OpenIdConnect;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.WebUtilities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.IdentityModel.JsonWebTokens;
using Microsoft.IdentityModel.Protocols.OpenIdConnect;
using Microsoft.IdentityModel.Tokens;
using Xunit;

namespace FitnessAnalytics.Server.Tests;

public sealed class AuthenticationTests
{
    private const string Issuer = "https://identity.example/";
    private const string ClientId = "fitness-test";
    private static readonly Uri Origin = new("https://fitness.example");

    [Fact]
    public async Task Login_isolates_profiles_requires_csrf_and_preserves_the_import_destination()
    {
        using var rsa = RSA.Create(2048);
        var key = new RsaSecurityKey(rsa) { KeyId = "test" };
        var metadata = new OpenIdConnectConfiguration
        {
            Issuer = Issuer,
            AuthorizationEndpoint = Issuer + "authorize",
            TokenEndpoint = Issuer + "token"
        };
        metadata.SigningKeys.Add(key);
        var tokens = new TokenEndpoint(key);
        var database = Guid.NewGuid().ToString();
        var postgres = Environment.GetEnvironmentVariable("FITNESS_TEST_POSTGRES");
        using var factory = new WebApplicationFactory<Program>().WithWebHostBuilder(host =>
        {
            host.UseSetting("Auth0:Authority", Issuer);
            host.UseSetting("Auth0:PublicOrigin", Origin.ToString());
            host.UseSetting("Auth0:ClientId", ClientId);
            host.UseSetting("Auth0:ClientSecret", "test-only");
            host.UseSetting("ConnectionStrings:DefaultConnection", postgres ?? "Host=unused");
            host.ConfigureServices(services =>
            {
                if (postgres == null)
                {
                    services.RemoveAll<IDbContextOptionsConfiguration<ApiContext>>();
                    services.AddDbContext<ApiContext>(o => o.UseInMemoryDatabase(database));
                }
                services.Configure<OpenIdConnectOptions>(OpenIdConnectDefaults.AuthenticationScheme, o =>
                {
                    o.Configuration = metadata;
                    o.BackchannelHttpHandler = tokens;
                });
            });
        });
        var browser = new WebApplicationFactoryClientOptions { BaseAddress = Origin, AllowAutoRedirect = false };
        using var first = factory.CreateClient(browser);
        using var second = factory.CreateClient(browser);
        Assert.Equal(HttpStatusCode.Unauthorized, (await first.GetAsync("/api/users/me")).StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await first.GetAsync("/api/workouts/bringAll")).StatusCode);

        async Task<HttpResponseMessage> Login(HttpClient client, string subject, string email, bool verified = true)
        {
            var start = await client.GetAsync("/api/auth/login?returnUrl=/treinos/importar");
            var query = QueryHelpers.ParseQuery(start.Headers.Location!.Query);
            Assert.Equal("S256", query["code_challenge_method"].ToString());
            Assert.Equal(Origin + "api/auth/callback", query["redirect_uri"].ToString());
            tokens.Prepare(query["nonce"].ToString(), query["code_challenge"].ToString(), database + subject,
                database + email, verified);
            return await client.PostAsync("/api/auth/callback", new FormUrlEncodedContent(
                new Dictionary<string, string> { ["code"] = "test-code", ["state"] = query["state"].ToString() }));
        }

        Assert.Equal("/treinos/importar", (await Login(first, "first", "first@example.test")).Headers.Location?.OriginalString);
        Assert.Equal("/treinos/importar", (await Login(second, "second", "second@example.test")).Headers.Location?.OriginalString);
        var profile = new { name = "Primeira pessoa" };
        Assert.Equal(HttpStatusCode.BadRequest, (await first.PutAsJsonAsync("/api/users/me", profile)).StatusCode);
        var session = await first.GetFromJsonAsync<Session>("/api/auth/session");
        first.DefaultRequestHeaders.Add("X-CSRF-Token", session!.CsrfToken);
        Assert.Equal(HttpStatusCode.OK, (await first.PutAsJsonAsync("/api/users/me", profile)).StatusCode);
        Assert.Equal(profile.name, (await first.GetFromJsonAsync<Profile>("/api/users/me"))!.Name);
        Assert.Equal(database + "second@example.test", (await second.GetFromJsonAsync<Profile>("/api/users/me"))!.Email);
        Assert.NotEqual(profile.name, (await second.GetFromJsonAsync<Profile>("/api/users/me"))!.Name);
        var evaluation = await first.PostAsJsonAsync("/api/evaluations", new { date = "2025-01-01", weightKg = 70 });
        Assert.Equal(HttpStatusCode.Created, evaluation.StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await second.GetAsync(evaluation.Headers.Location)).StatusCode);
        var secondSession = await second.GetFromJsonAsync<Session>("/api/auth/session");
        second.DefaultRequestHeaders.Add("X-CSRF-Token", secondSession!.CsrfToken);
        var edit = await second.PutAsJsonAsync(evaluation.Headers.Location, new { date = "2025-01-01", weightKg = 80 });
        Assert.Equal(HttpStatusCode.NotFound, edit.StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await first.GetAsync(evaluation.Headers.Location)).StatusCode);

        var logout = await first.PostAsync("/api/auth/logout", null);
        Assert.Equal("/v2/logout", logout.Headers.Location?.AbsolutePath);
        Assert.Equal(HttpStatusCode.Unauthorized, (await first.GetAsync("/api/users/me")).StatusCode);
        Assert.Equal("/entrar?erro=cadastro", (await Login(first, "unrelated", "second@example.test")).Headers.Location?.OriginalString);
        Assert.Equal("/entrar?erro=cadastro", (await Login(first, "unverified", "new@example.test", false)).Headers.Location?.OriginalString);
        Assert.Equal(HttpStatusCode.Unauthorized, (await first.GetAsync("/api/users/me")).StatusCode);
        await Login(first, "first", "first@example.test");
        Assert.Equal(profile.name, (await first.GetFromJsonAsync<Profile>("/api/users/me"))!.Name);
    }

    private sealed record Profile(string Email, string Name);
    private sealed record Session(string CsrfToken);

    private sealed class TokenEndpoint(SecurityKey key) : HttpMessageHandler
    {
        private string expectedChallenge = "";
        private string token = "";

        public void Prepare(string nonce, string challenge, string subject, string email, bool verified)
        {
            expectedChallenge = challenge;
            token = new JsonWebTokenHandler().CreateToken(new SecurityTokenDescriptor
            {
                Issuer = Issuer, Audience = ClientId,
                SigningCredentials = new SigningCredentials(key, SecurityAlgorithms.RsaSha256),
                Claims = new Dictionary<string, object>
                {
                    ["sub"] = subject, ["email"] = email, ["email_verified"] = verified, ["nonce"] = nonce
                }
            });
        }

        protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken ct)
        {
            var form = QueryHelpers.ParseQuery(await request.Content!.ReadAsStringAsync(ct));
            var challenge = SHA256.HashData(Encoding.ASCII.GetBytes(form["code_verifier"].ToString()));
            Assert.Equal(expectedChallenge, Base64UrlEncoder.Encode(challenge));
            return new HttpResponseMessage(HttpStatusCode.OK)
            {
                Content = JsonContent.Create(new { id_token = token, access_token = "fixture", token_type = "Bearer" })
            };
        }
    }
}
