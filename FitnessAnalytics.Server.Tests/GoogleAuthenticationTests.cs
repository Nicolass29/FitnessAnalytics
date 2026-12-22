using System.Net;
using System.Net.Http.Json;
using System.Security.Cryptography;
using System.Text;
using FitnessAnalytics.Server;
using FitnessAnalytics.Server.Authentication;
using FitnessAnalytics.Server.Data;
using Microsoft.AspNetCore.Authentication.Google;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.WebUtilities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Logging;
using Xunit;

namespace FitnessAnalytics.Server.Tests;

public sealed class GoogleAuthenticationTests
{
    private const string CallbackPath = "/api/auth/google/oauth-response";
    private const string Avatar = "https://lh3.googleusercontent.com/a/profile";
    private const string Password = "Teste-Seguro123!";
    private static readonly Uri Origin = new("https://fitness.example");

    [Fact]
    public async Task Google_token_rejection_logs_only_the_known_error_code()
    {
        const string privateDescription = "Descrição privada do provedor";
        using var google = new GoogleBackchannel { TokenErrorDescription = privateDescription };
        var logger = new OAuthTestLogger();
        using var factory = CreateFactory(Guid.NewGuid().ToString("N"), google)
            .WithWebHostBuilder(host => host.ConfigureServices(services =>
                services.AddSingleton<ILogger<GoogleLoginConfiguration>>(logger)));
        using var client = factory.CreateClient(new WebApplicationFactoryClientOptions
        {
            BaseAddress = Origin,
            AllowAutoRedirect = false
        });

        using var start = await client.GetAsync("/api/auth/google/login");
        var query = QueryHelpers.ParseQuery(start.Headers.Location!.Query);
        google.Prepare("unused", "unused@example.test", true, query["code_challenge"].ToString());
        using var callback = await client.GetAsync(QueryHelpers.AddQueryString(CallbackPath,
            new Dictionary<string, string?> { ["state"] = query["state"].ToString(), ["code"] = "google-code" }));

        Assert.Equal(HttpStatusCode.Redirect, callback.StatusCode);
        Assert.Equal("/?google=falha", callback.Headers.Location?.OriginalString);
        Assert.Equal("O login com Google falhou. Motivo invalid_client.", logger.Message);
        Assert.Null(logger.Exception);
    }

    [Fact]
    public async Task Google_callback_uses_the_configured_https_origin_behind_the_edge_proxy()
    {
        using var factory = CreateFactory(Guid.NewGuid().ToString("N"), new GoogleBackchannel())
            .WithWebHostBuilder(host => host.UseSetting("Hosting:PublicOrigin", Origin.GetLeftPart(UriPartial.Authority)));
        using var client = factory.CreateClient(new WebApplicationFactoryClientOptions
        {
            BaseAddress = new Uri("http://fitness.example"),
            AllowAutoRedirect = false
        });

        using var response = await client.GetAsync("/api/auth/google/login");
        Assert.Equal(HttpStatusCode.Redirect, response.StatusCode);
        var query = QueryHelpers.ParseQuery(response.Headers.Location!.Query);
        Assert.Equal(Origin.GetLeftPart(UriPartial.Authority) + CallbackPath, query["redirect_uri"].ToString());
    }

    [Fact]
    public async Task Pilot_admits_only_invited_verified_google_accounts_and_rejects_local_registration()
    {
        var testId = Guid.NewGuid().ToString("N");
        var email = testId + "@gmail.com";
        var google = new GoogleBackchannel();
        using var factory = CreateFactory(testId, google, invitedEmail: email.ToUpperInvariant());
        using var visitor = factory.CreateClient(new WebApplicationFactoryClientOptions
        {
            BaseAddress = Origin,
            AllowAutoRedirect = false
        });

        using var health = await visitor.GetAsync("/healthz");
        Assert.Equal(HttpStatusCode.OK, health.StatusCode);

        var csrf = (await visitor.GetFromJsonAsync<Csrf>("/api/auth/csrf"))!;
        visitor.DefaultRequestHeaders.Add("X-CSRF-Token", csrf.CsrfToken);
        using var registration = await visitor.PostAsJsonAsync("/api/auth/register", new { name = "Pessoa", email, password = Password });
        using var login = await visitor.PostAsJsonAsync("/api/auth/login", new { email, password = Password });
        Assert.Equal(HttpStatusCode.Forbidden, registration.StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, login.StatusCode);

        async Task<string?> SignIn(string address, bool verified)
        {
            using var start = await visitor.GetAsync("/api/auth/google/login");
            Assert.Equal(HttpStatusCode.Redirect, start.StatusCode);
            var query = QueryHelpers.ParseQuery(start.Headers.Location!.Query);
            google.Prepare(testId + address, address, verified, query["code_challenge"].ToString());
            using var remote = await visitor.GetAsync(QueryHelpers.AddQueryString(CallbackPath,
                new Dictionary<string, string?> { ["state"] = query["state"].ToString(), ["code"] = "google-code" }));
            Assert.Equal(HttpStatusCode.Redirect, remote.StatusCode);
            using var finish = await visitor.GetAsync(remote.Headers.Location);
            return finish.Headers.Location?.OriginalString;
        }

        Assert.Equal("/login?google=convite", await SignIn("outside-" + email, verified: true));
        Assert.Equal("/login?google=email-nao-verificado", await SignIn(email, verified: false));
        Assert.Equal(HttpStatusCode.Unauthorized, (await visitor.GetAsync("/api/auth/me")).StatusCode);
        Assert.Equal("/dashboard", await SignIn(email, verified: true));
        Assert.Equal(email, (await visitor.GetFromJsonAsync<Session>("/api/auth/me"))!.Email);

        using var scope = factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<ApiContext>();
        Assert.False(await db.Users.AnyAsync(user => user.Email == "outside-" + email));

        for (var attempt = 0; attempt < 25; attempt++)
        {
            using var unavailable = await visitor.GetAsync("/api/auth/login");
            Assert.Equal(HttpStatusCode.NotFound, unavailable.StatusCode);
        }

        using var throttled = await visitor.GetAsync("/api/auth/google/login");
        Assert.Equal(HttpStatusCode.TooManyRequests, throttled.StatusCode);
    }

    [Fact]
    public async Task Google_uses_verified_subject_and_requires_consent_from_the_existing_profile()
    {
        var testId = Guid.NewGuid().ToString("N");
        var email = testId + "@example.test";
        var localEmail = "local-" + email;
        var google = new GoogleBackchannel();
        using var factory = CreateFactory(testId, google);
        var browser = new WebApplicationFactoryClientOptions { BaseAddress = Origin, AllowAutoRedirect = false };
        using var visitor = factory.CreateClient(browser);
        using var existing = factory.CreateClient(browser);

        var providers = await visitor.GetFromJsonAsync<Providers>("/api/auth/providers");
        Assert.True(providers!.GoogleLoginAvailable);
        Assert.Equal(HttpStatusCode.Unauthorized, (await visitor.PostAsync("/api/auth/google/link", null)).StatusCode);
        Assert.Equal("/login?google=falha", (await visitor.GetAsync("/api/auth/google/callback")).Headers.Location?.OriginalString);

        async Task<HttpResponseMessage> Complete(HttpClient client, HttpResponseMessage start, string sub, string address, bool verified = true)
        {
            Assert.Equal(HttpStatusCode.Redirect, start.StatusCode);
            var authorization = start.Headers.Location!;
            Assert.Equal("accounts.google.com", authorization.Host);
            var query = QueryHelpers.ParseQuery(authorization.Query);
            Assert.Equal("S256", query["code_challenge_method"].ToString());
            Assert.Equal("openid profile email", query["scope"].ToString());
            Assert.Equal(Origin.GetLeftPart(UriPartial.Authority) + CallbackPath, query["redirect_uri"].ToString());
            google.Prepare(sub, address, verified, query["code_challenge"].ToString());

            using var remote = await client.GetAsync(QueryHelpers.AddQueryString(CallbackPath,
                new Dictionary<string, string?> { ["state"] = query["state"].ToString(), ["code"] = "google-code" }));
            Assert.Equal(HttpStatusCode.Redirect, remote.StatusCode);
            Assert.Contains("/api/auth/google/callback?flow=", remote.Headers.Location?.OriginalString);
            return await client.GetAsync(remote.Headers.Location);
        }

        using var unverified = await Complete(visitor, await visitor.GetAsync("/api/auth/google/login"),
            testId + "unverified", email, verified: false);
        Assert.Equal("/login?google=email-nao-verificado", unverified.Headers.Location?.OriginalString);
        Assert.Equal(HttpStatusCode.Unauthorized, (await visitor.GetAsync("/api/auth/me")).StatusCode);

        var sub = testId + "new";
        using var created = await Complete(visitor,
            await visitor.GetAsync("/api/auth/google/login?returnUrl=https%3A%2F%2Fother.example%2F"), sub, email);
        Assert.Equal("/dashboard", created.Headers.Location?.OriginalString);
        var me = (await visitor.GetFromJsonAsync<Session>("/api/auth/me"))!;
        Assert.Equal(email, me.Email);
        Assert.Equal("Perfil Google", me.Nome);
        Assert.Equal(Avatar, me.AvatarUrl);
        Assert.True(me.Authenticated);
        Assert.True(me.GoogleLinked);
        Assert.False(me.AdultConfirmed);
        Assert.Equal(HttpStatusCode.Forbidden, (await visitor.GetAsync("/api/users/me")).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, (await visitor.PostAsJsonAsync("/api/auth/confirm-adult", new { adultConfirmed = true })).StatusCode);
        using var confirmation = new HttpRequestMessage(HttpMethod.Post, "/api/auth/confirm-adult");
        confirmation.Headers.Add("X-CSRF-Token", me.CsrfToken);
        confirmation.Content = JsonContent.Create(new { adultConfirmed = true });
        Assert.Equal(HttpStatusCode.NoContent, (await visitor.SendAsync(confirmation)).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await visitor.GetAsync("/api/users/me")).StatusCode);
        using var export = await visitor.GetAsync("/api/users/me/export");
        Assert.Equal(HttpStatusCode.OK, export.StatusCode);
        Assert.Equal("application/zip", export.Content.Headers.ContentType?.MediaType);
        Assert.Equal("DENY", Assert.Single(export.Headers.GetValues("X-Frame-Options")));
        Assert.Contains("frame-ancestors 'none'", Assert.Single(export.Headers.GetValues("Content-Security-Policy")));
        Assert.Equal("no-referrer", Assert.Single(export.Headers.GetValues("Referrer-Policy")));
        Assert.Contains("camera=()", Assert.Single(export.Headers.GetValues("Permissions-Policy")));
        using (var scope = factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<ApiContext>();
            var user = await db.Users.SingleAsync(u => u.Id == me.Id);
            Assert.True(user.EmailConfirmed);
            Assert.Null(user.PasswordHash);
            Assert.Contains(await db.UserLogins.ToListAsync(), login => login.ProviderKey == sub && login.UserId == me.Id);
        }

        Assert.Equal(HttpStatusCode.NoContent, (await LogoutAsync(visitor, me.CsrfToken)).StatusCode);
        using var repeat = await Complete(visitor, await visitor.GetAsync("/api/auth/google/login?returnUrl=%2Ftreinos%2Fimportar"),
            sub, "changed-" + email);
        Assert.Equal("/treinos/importar", repeat.Headers.Location?.OriginalString);
        var repeated = (await visitor.GetFromJsonAsync<Session>("/api/auth/me"))!;
        Assert.Equal(me.Id, repeated.Id);
        Assert.True(repeated.AdultConfirmed);
        Assert.Equal(email, repeated.Email);
        Assert.Equal(HttpStatusCode.NoContent, (await LogoutAsync(visitor, repeated.CsrfToken)).StatusCode);

        var csrf = (await existing.GetFromJsonAsync<Csrf>("/api/auth/csrf"))!;
        existing.DefaultRequestHeaders.Add("X-CSRF-Token", csrf.CsrfToken);
        await RegistrationMailbox.CreateAccountAsync(factory.Services, existing, localEmail, "Conta local", Password);
        var localSub = testId + "local";
        using var conflict = await Complete(visitor, await visitor.GetAsync("/api/auth/google/login"), localSub, localEmail);
        Assert.Equal("/login?google=conta-existente", conflict.Headers.Location?.OriginalString);
        Assert.Equal(HttpStatusCode.Unauthorized, (await visitor.GetAsync("/api/auth/me")).StatusCode);

        Assert.Equal(HttpStatusCode.NoContent,
            (await existing.PostAsJsonAsync("/api/auth/login", new { email = localEmail, password = Password })).StatusCode);
        existing.DefaultRequestHeaders.Remove("X-CSRF-Token");
        var localSession = (await existing.GetFromJsonAsync<Session>("/api/auth/me"))!;
        Assert.False(localSession.GoogleLinked);
        Assert.Equal(HttpStatusCode.BadRequest, (await existing.PostAsync("/api/auth/google/link", null)).StatusCode);

        Task<HttpResponseMessage> BeginLink() => existing.PostAsync("/api/auth/google/link", new FormUrlEncodedContent(
            new Dictionary<string, string> { ["__RequestVerificationToken"] = localSession.CsrfToken }));
        using var wrongEmail = await Complete(existing, await BeginLink(), localSub, "wrong-" + email);
        Assert.Equal("/perfil?google=email-diferente", wrongEmail.Headers.Location?.OriginalString);
        using var linked = await Complete(existing, await BeginLink(), localSub, localEmail);
        Assert.Equal("/perfil?google=vinculado", linked.Headers.Location?.OriginalString);

        using var googleLocal = await Complete(visitor, await visitor.GetAsync("/api/auth/google/login"), localSub, localEmail);
        Assert.Equal("/dashboard", googleLocal.Headers.Location?.OriginalString);
        var afterLink = (await visitor.GetFromJsonAsync<Session>("/api/auth/me"))!;
        Assert.Equal(localSession.Id, afterLink.Id);
        Assert.Equal("Conta local", afterLink.Nome);
        Assert.True(afterLink.GoogleLinked);
    }

    private static Task<HttpResponseMessage> LogoutAsync(HttpClient client, string token)
    {
        var request = new HttpRequestMessage(HttpMethod.Post, "/api/auth/logout");
        request.Headers.Add("X-CSRF-Token", token);
        return client.SendAsync(request);
    }

    private static WebApplicationFactory<Program> CreateFactory(string database, HttpMessageHandler backchannel, string? invitedEmail = null) =>
        new WebApplicationFactory<Program>().WithWebHostBuilder(host =>
        {
            host.UseEnvironment("Testing");
            RegistrationMailbox.Configure(host);
            host.UseSetting("Authentication:Google:ClientId", "google-test");
            host.UseSetting("Authentication:Google:ClientSecret", "fixture-only");
            if (invitedEmail is not null)
            {
                host.UseSetting("Pilot:Enabled", "true");
                host.UseSetting("Pilot:AllowedEmails:0", invitedEmail);
            }
            var postgres = Environment.GetEnvironmentVariable("FITNESS_TEST_POSTGRES");
            host.UseSetting("ConnectionStrings:DefaultConnection", postgres ?? "Host=unused");
            host.ConfigureServices(services =>
            {
                if (postgres is null)
                {
                    services.RemoveAll<IDbContextOptionsConfiguration<ApiContext>>();
                    services.AddDbContext<ApiContext>(options => options.UseInMemoryDatabase(database)
                        .ConfigureWarnings(warnings => warnings.Ignore(InMemoryEventId.TransactionIgnoredWarning)));
                }
                services.Configure<GoogleOptions>(GoogleDefaults.AuthenticationScheme, options => options.BackchannelHttpHandler = backchannel);
            });
        });

    [Fact]
    public async Task Disabled_google_is_unavailable_even_with_configured_credentials()
    {
        using var factory = CreateFactory(Guid.NewGuid().ToString("N"), new GoogleBackchannel())
            .WithWebHostBuilder(host => host.UseSetting("Authentication:Google:Enabled", "false"));
        using var client = factory.CreateClient(new() { BaseAddress = new Uri("https://fitness.example"), AllowAutoRedirect = false });
        Assert.False((await client.GetFromJsonAsync<Providers>("/api/auth/providers"))!.GoogleLoginAvailable);
        Assert.Equal(HttpStatusCode.NotFound, (await client.GetAsync("/api/auth/google/login")).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await client.GetAsync("/api/auth/google/callback")).StatusCode);
    }

    private sealed record Providers(bool GoogleLoginAvailable);
    private sealed record Session(int Id, string Email, string Nome, string? AvatarUrl, bool Authenticated, bool GoogleLinked, string CsrfToken, bool AdultConfirmed);
    private sealed record Csrf(string CsrfToken);

    private sealed class OAuthTestLogger : ILogger<GoogleLoginConfiguration>
    {
        public string? Message { get; private set; }
        public Exception? Exception { get; private set; }

        public IDisposable? BeginScope<TState>(TState state) where TState : notnull => null;
        public bool IsEnabled(LogLevel logLevel) => true;

        public void Log<TState>(LogLevel logLevel, EventId eventId, TState state, Exception? exception,
            Func<TState, Exception?, string> formatter)
        {
            Message = formatter(state, exception);
            Exception = exception;
        }
    }

    private sealed class GoogleBackchannel : HttpMessageHandler
    {
        public string? TokenErrorDescription { get; init; }
        private string sub = "";
        private string email = "";
        private string challenge = "";
        private bool verified;

        public void Prepare(string subject, string address, bool emailVerified, string codeChallenge)
        {
            sub = subject;
            email = address;
            verified = emailVerified;
            challenge = codeChallenge;
        }

        protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken ct)
        {
            if (request.Method == HttpMethod.Post)
            {
                var form = QueryHelpers.ParseQuery(await request.Content!.ReadAsStringAsync(ct));
                Assert.Equal("google-code", form["code"].ToString());
                Assert.Equal(Origin.GetLeftPart(UriPartial.Authority) + CallbackPath, form["redirect_uri"].ToString());
                var verifier = SHA256.HashData(Encoding.ASCII.GetBytes(form["code_verifier"].ToString()));
                Assert.Equal(challenge, WebEncoders.Base64UrlEncode(verifier));
                if (TokenErrorDescription is { } description)
                    return new HttpResponseMessage(HttpStatusCode.Unauthorized)
                    {
                        Content = JsonContent.Create(new { error = "invalid_client", error_description = description })
                    };

                return new HttpResponseMessage(HttpStatusCode.OK)
                {
                    Content = JsonContent.Create(new { access_token = "fixture", token_type = "Bearer" })
                };
            }

            Assert.Equal("https://openidconnect.googleapis.com/v1/userinfo", request.RequestUri?.AbsoluteUri);
            Assert.Equal("Bearer fixture", request.Headers.Authorization?.ToString());
            return new HttpResponseMessage(HttpStatusCode.OK)
            {
                Content = JsonContent.Create(new { sub, email, email_verified = verified, name = "Perfil Google", picture = Avatar })
            };
        }
    }
}
