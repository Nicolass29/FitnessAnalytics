using System.Net;
using System.Net.Http.Json;
using System.Security.Cryptography;
using System.Text;
using FitnessAnalytics.Server;
using FitnessAnalytics.Server.Data;
using FitnessAnalytics.Server.Dtos.Diet;
using FitnessAnalytics.Server.Dtos.MealLogs;
using FitnessAnalytics.Server.Models;
using Microsoft.AspNetCore.Authentication.OpenIdConnect;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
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
        using var factory = new WebApplicationFactory<Program>().WithWebHostBuilder(host =>
        {
            host.UseSetting("Auth0:Authority", Issuer);
            host.UseSetting("Auth0:PublicOrigin", Origin.ToString());
            host.UseSetting("Auth0:ClientId", ClientId);
            host.UseSetting("Auth0:ClientSecret", "test-only");
            UseTestDatabase(host, database);
            host.ConfigureServices(services =>
            {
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

        async Task<HttpResponseMessage> Login(HttpClient client, string subject, string email, bool verified = true,
            string? returnUrl = "/treinos/importar")
        {
            var start = await client.GetAsync(returnUrl is null
                ? "/api/auth/login"
                : QueryHelpers.AddQueryString("/api/auth/login", "returnUrl", returnUrl));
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
        var session = await first.GetFromJsonAsync<Session>("/api/auth/me");
        first.DefaultRequestHeaders.Add("X-CSRF-Token", session!.CsrfToken);
        Assert.Equal(HttpStatusCode.OK, (await first.PutAsJsonAsync("/api/users/me", profile)).StatusCode);
        Assert.Equal(profile.name, (await first.GetFromJsonAsync<Profile>("/api/users/me"))!.Name);
        Assert.Equal(database + "second@example.test", (await second.GetFromJsonAsync<Profile>("/api/users/me"))!.Email);
        Assert.NotEqual(profile.name, (await second.GetFromJsonAsync<Profile>("/api/users/me"))!.Name);
        var evaluation = await first.PostAsJsonAsync("/api/evaluations", new { date = "2025-01-01", weightKg = 70 });
        Assert.Equal(HttpStatusCode.Created, evaluation.StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await second.GetAsync(evaluation.Headers.Location)).StatusCode);
        var secondSession = await second.GetFromJsonAsync<Session>("/api/auth/me");
        second.DefaultRequestHeaders.Add("X-CSRF-Token", secondSession!.CsrfToken);
        var edit = await second.PutAsJsonAsync(evaluation.Headers.Location, new { date = "2025-01-01", weightKg = 80 });
        Assert.Equal(HttpStatusCode.NotFound, edit.StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await first.GetAsync(evaluation.Headers.Location)).StatusCode);

        var logout = await first.PostAsync("/api/auth/logout", null);
        Assert.Equal("/v2/logout", (await logout.Content.ReadFromJsonAsync<ExternalLogout>())!.RedirectUrl.AbsolutePath);
        Assert.Equal(HttpStatusCode.Unauthorized, (await first.GetAsync("/api/users/me")).StatusCode);
        Assert.Equal("/login?erro=cadastro", (await Login(first, "unrelated", "second@example.test")).Headers.Location?.OriginalString);
        Assert.Equal("/login?erro=cadastro", (await Login(first, "unverified", "new@example.test", false)).Headers.Location?.OriginalString);
        Assert.Equal(HttpStatusCode.Unauthorized, (await first.GetAsync("/api/users/me")).StatusCode);
        Assert.Equal("/dashboard", (await Login(first, "first", "first@example.test", returnUrl: null)).Headers.Location?.OriginalString);
        Assert.Equal(profile.name, (await first.GetFromJsonAsync<Profile>("/api/users/me"))!.Name);
    }

    [Fact]
    public async Task Local_registration_and_login_protect_sessions_and_isolate_accounts()
    {
        const string frontend = "https://app.fitness.example";
        const string password = "Senha-Forte123";
        var firstEmail = $"{Guid.NewGuid():N}@example.test";
        var secondEmail = $"{Guid.NewGuid():N}@example.test";
        using var factory = new WebApplicationFactory<Program>().WithWebHostBuilder(host =>
        {
            host.UseEnvironment("Testing");
            host.UseSetting("Frontend:Origin", frontend);
            UseTestDatabase(host, Guid.NewGuid().ToString());
            host.ConfigureServices(services => services.AddControllers().AddApplicationPart(typeof(RoleTestController).Assembly));
        });
        var browser = new WebApplicationFactoryClientOptions { BaseAddress = Origin, AllowAutoRedirect = false };
        using var first = factory.CreateClient(browser);
        using var second = factory.CreateClient(browser);

        using var challenge = await first.GetAsync("/api/auth/me");
        Assert.Equal(HttpStatusCode.Unauthorized, challenge.StatusCode);
        Assert.Equal("application/json", challenge.Content.Headers.ContentType?.MediaType);
        Assert.Null(challenge.Headers.Location);
        Assert.Equal(HttpStatusCode.BadRequest,
            (await first.PostAsJsonAsync("/api/auth/register", new { name = "Pessoa", email = firstEmail, password })).StatusCode);

        await AddCsrfAsync(first);
        var weak = await first.PostAsJsonAsync("/api/auth/register", new { name = "Pessoa", email = firstEmail, password = "fraca" });
        Assert.Equal(HttpStatusCode.BadRequest, weak.StatusCode);
        Assert.Contains("12 caracteres", (await weak.Content.ReadFromJsonAsync<ApiMessage>())!.Message);
        Assert.Equal(HttpStatusCode.Created,
            (await first.PostAsJsonAsync("/api/auth/register", new { name = "Primeira", email = firstEmail, password })).StatusCode);
        Assert.Equal(HttpStatusCode.Conflict,
            (await first.PostAsJsonAsync("/api/auth/register", new { name = "Duplicada", email = firstEmail.ToUpperInvariant(), password })).StatusCode);

        await AddCsrfAsync(second);
        Assert.Equal(HttpStatusCode.Created,
            (await second.PostAsJsonAsync("/api/auth/register", new { name = "Segunda", email = secondEmail, password })).StatusCode);

        using var scope = factory.Services.CreateScope();
        var users = scope.ServiceProvider.GetRequiredService<UserManager<User>>();
        var firstAccount = (await users.FindByEmailAsync(firstEmail))!;
        Assert.False(string.IsNullOrWhiteSpace(firstAccount.PasswordHash));
        Assert.NotEqual(password, firstAccount.PasswordHash);
        var roles = scope.ServiceProvider.GetRequiredService<RoleManager<IdentityRole<int>>>();
        if (!await roles.RoleExistsAsync("reviewer"))
            Assert.True((await roles.CreateAsync(new IdentityRole<int>("reviewer"))).Succeeded);
        Assert.True((await users.AddToRoleAsync(firstAccount, "reviewer")).Succeeded);

        for (var attempt = 0; attempt < 5; ++attempt)
        {
            Assert.Equal(HttpStatusCode.Unauthorized,
                (await first.PostAsJsonAsync("/api/auth/login", new { email = firstEmail, password = "incorreta" })).StatusCode);
        }

        Assert.Equal(HttpStatusCode.Unauthorized,
            (await first.PostAsJsonAsync("/api/auth/login", new { email = firstEmail, password })).StatusCode);
        var db = scope.ServiceProvider.GetRequiredService<ApiContext>();
        await db.Entry(firstAccount).ReloadAsync();
        Assert.True(await users.IsLockedOutAsync(firstAccount));
        Assert.True((await users.SetLockoutEndDateAsync(firstAccount, DateTimeOffset.UtcNow.AddMinutes(-1))).Succeeded);

        var login = await first.PostAsJsonAsync("/api/auth/login", new { email = firstEmail.ToUpperInvariant(), password });
        Assert.Equal(HttpStatusCode.NoContent, login.StatusCode);
        var cookie = Assert.Single(login.Headers.GetValues("Set-Cookie"), value => value.StartsWith("__Host-fitness-session="));
        Assert.Contains("httponly", cookie, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("secure", cookie, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("samesite=lax", cookie, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("path=/", cookie, StringComparison.OrdinalIgnoreCase);
        var firstSession = (await first.GetFromJsonAsync<Session>("/api/auth/me"))!;
        Assert.Equal(firstAccount.Id, firstSession.Id);
        Assert.Equal(firstEmail, firstSession.Email);
        Assert.Equal("Primeira", firstSession.Nome);
        Assert.Equal(new[] { "reviewer" }, firstSession.Roles);

        using var noDiet = await first.GetAsync("/api/diet/current");
        Assert.Equal(HttpStatusCode.OK, noDiet.StatusCode);
        Assert.Null(await noDiet.Content.ReadFromJsonAsync<DietResponse>());
        using var noAdherence = await first.GetAsync("/api/meal-logs/adherence?days=7");
        Assert.Equal(HttpStatusCode.OK, noAdherence.StatusCode);
        var emptyAdherence = (await noAdherence.Content.ReadFromJsonAsync<MealAdherenceResponse>())!;
        Assert.Equal(7, emptyAdherence.Days);
        Assert.Empty(emptyAdherence.Daily);
        Assert.Equal(0, emptyAdherence.MealsPerDay);
        Assert.Equal(0, emptyAdherence.Summary.Planned);
        Assert.Null(emptyAdherence.Summary.Percent);
        using var noExport = await first.GetAsync("/api/diets/current/export");
        Assert.Equal(HttpStatusCode.OK, noExport.StatusCode);
        Assert.Null(await noExport.Content.ReadFromJsonAsync<DietResponse>());

        db.Diets.Add(new Diet
        {
            UserId = firstAccount.Id,
            Goal = "Manutenção",
            DailyCalories = 2000,
            IsActive = true,
            Meals = [new Meal { Name = "Almoço", Time = new TimeOnly(12, 0) }]
        });
        await db.SaveChangesAsync();
        var activeDiet = await first.GetFromJsonAsync<DietResponse>("/api/diet/current");
        Assert.Equal(2000, activeDiet!.DailyCalories);
        Assert.Single(activeDiet.Meals);
        var activeAdherence = await first.GetFromJsonAsync<MealAdherenceResponse>("/api/meal-logs/adherence?days=7");
        Assert.Equal(7, activeAdherence!.Daily.Count);
        Assert.Equal(1, activeAdherence.MealsPerDay);
        using var export = await first.GetAsync("/api/diets/current/export");
        Assert.Equal(HttpStatusCode.OK, export.StatusCode);
        Assert.Equal("application/vnd.openxmlformats-officedocument.spreadsheetml.sheet", export.Content.Headers.ContentType?.MediaType);

        Assert.Equal(HttpStatusCode.OK, (await first.GetAsync("/api/test/role")).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, (await first.PostAsync("/api/auth/logout", null)).StatusCode);
        SetCsrf(first, firstSession.CsrfToken);

        Assert.Equal(HttpStatusCode.NoContent, (await second.PostAsJsonAsync("/api/auth/login", new { email = secondEmail, password })).StatusCode);
        using var forbidden = await second.GetAsync("/api/test/role");
        Assert.Equal(HttpStatusCode.Forbidden, forbidden.StatusCode);
        Assert.Equal("application/json", forbidden.Content.Headers.ContentType?.MediaType);
        Assert.Null(forbidden.Headers.Location);
        Assert.NotEqual(firstSession.Id, (await second.GetFromJsonAsync<Session>("/api/auth/me"))!.Id);
        Assert.Null(await second.GetFromJsonAsync<DietResponse>("/api/diet/current"));
        var evaluation = await first.PostAsJsonAsync("/api/evaluations", new { date = "2025-01-01", weightKg = 70 });
        Assert.Equal(HttpStatusCode.Created, evaluation.StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await second.GetAsync(evaluation.Headers.Location)).StatusCode);

        Assert.Equal(HttpStatusCode.NoContent, (await first.PostAsync("/api/auth/logout", null)).StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await first.GetAsync("/api/auth/me")).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await second.GetAsync("/api/auth/me")).StatusCode);

        using var preflight = new HttpRequestMessage(HttpMethod.Options, "/api/auth/register");
        preflight.Headers.Add("Origin", frontend);
        preflight.Headers.Add("Access-Control-Request-Method", "POST");
        preflight.Headers.Add("Access-Control-Request-Headers", "content-type,x-csrf-token");
        using var allowed = await first.SendAsync(preflight);
        Assert.Equal(frontend, Assert.Single(allowed.Headers.GetValues("Access-Control-Allow-Origin")));
        Assert.Equal("true", Assert.Single(allowed.Headers.GetValues("Access-Control-Allow-Credentials")));
        using var disallowed = new HttpRequestMessage(HttpMethod.Options, "/api/auth/register");
        disallowed.Headers.Add("Origin", "https://other.example");
        disallowed.Headers.Add("Access-Control-Request-Method", "POST");
        Assert.False((await first.SendAsync(disallowed)).Headers.Contains("Access-Control-Allow-Origin"));
    }

    private static async Task AddCsrfAsync(HttpClient client)
    {
        var csrf = await client.GetFromJsonAsync<Csrf>("/api/auth/csrf");
        SetCsrf(client, csrf!.CsrfToken);
    }

    private static void SetCsrf(HttpClient client, string token)
    {
        client.DefaultRequestHeaders.Remove("X-CSRF-Token");
        client.DefaultRequestHeaders.Add("X-CSRF-Token", token);
    }

    private static void UseTestDatabase(IWebHostBuilder host, string database)
    {
        var postgres = Environment.GetEnvironmentVariable("FITNESS_TEST_POSTGRES");
        host.UseSetting("ConnectionStrings:DefaultConnection", postgres ?? "Host=unused");
        if (postgres != null) return;

        host.ConfigureServices(services =>
        {
            services.RemoveAll<IDbContextOptionsConfiguration<ApiContext>>();
            services.AddDbContext<ApiContext>(o => o.UseInMemoryDatabase(database));
        });
    }

    private sealed record Profile(string Email, string Name);
    private sealed record Session(int Id, string Email, string Nome, string[] Roles, string CsrfToken);
    private sealed record Csrf(string CsrfToken);
    private sealed record ApiMessage(string Message);
    private sealed record ExternalLogout(Uri RedirectUrl);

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

[ApiController]
[Authorize(Roles = "reviewer")]
[Route("api/test/role")]
public sealed class RoleTestController : ControllerBase
{
    [HttpGet]
    public IActionResult Check() => Ok();
}
