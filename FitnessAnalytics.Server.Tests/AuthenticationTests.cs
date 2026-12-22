using System.IO.Compression;
using System.Net;
using System.Net.Http.Json;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using ClosedXML.Excel;
using FitnessAnalytics.Server;
using FitnessAnalytics.Server.Data;
using FitnessAnalytics.Server.Dtos.Diet;
using FitnessAnalytics.Server.Dtos.Evaluations;
using FitnessAnalytics.Server.Dtos.MealLogs;
using FitnessAnalytics.Server.Models;
using Microsoft.AspNetCore.Authentication.OpenIdConnect;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http.Timeouts;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc.Filters;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.WebUtilities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.IdentityModel.JsonWebTokens;
using Microsoft.IdentityModel.Protocols.OpenIdConnect;
using Microsoft.IdentityModel.Tokens;
using UglyToad.PdfPig.Content;
using UglyToad.PdfPig.Core;
using UglyToad.PdfPig.Fonts.Standard14Fonts;
using UglyToad.PdfPig.Writer;
using Xunit;

namespace FitnessAnalytics.Server.Tests;

public sealed class AuthenticationTests
{
    private const string Issuer = "https://identity.example/";
    private const string ClientId = "fitness-test";
    private static readonly Uri Origin = new("https://fitness.example");

    [Theory]
    [InlineData(Sex.Male, "male", "Male")]
    [InlineData(Sex.Female, "female", "Female")]
    [InlineData(Sex.Other, "other", "Other")]
    public void Profile_sex_uses_lowercase_for_writes_and_accepts_legacy_casing(Sex sex, string stored, string legacy)
    {
        var options = new DbContextOptionsBuilder<ApiContext>()
            .UseNpgsql("Host=unused")
            .UseSnakeCaseNamingConvention()
            .Options;
        using var db = new ApiContext(options);
        var converter = db.Model.FindEntityType(typeof(User))!.FindProperty(nameof(User.Sex))!.GetValueConverter()!;

        Assert.Equal(stored, converter.ConvertToProvider(sex));
        Assert.Equal(sex, converter.ConvertFromProvider(stored));
        Assert.Equal(sex, converter.ConvertFromProvider(legacy));
        Assert.Null(converter.ConvertToProvider(null));
        Assert.Null(converter.ConvertFromProvider(null));
    }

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
        var profile = new { name = "Primeira pessoa", contactEmail = "contato-federado@example.test" };
        Assert.Equal(HttpStatusCode.BadRequest, (await first.PutAsJsonAsync("/api/users/me", profile)).StatusCode);
        var session = await first.GetFromJsonAsync<Session>("/api/auth/me");
        Assert.False(session!.AdultConfirmed);
        Assert.Equal(HttpStatusCode.Forbidden, (await first.GetAsync("/api/users/me")).StatusCode);
        first.DefaultRequestHeaders.Add("X-CSRF-Token", session.CsrfToken);
        Assert.Equal(HttpStatusCode.NoContent,
            (await first.PostAsJsonAsync("/api/auth/confirm-adult", new { adultConfirmed = true })).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await first.PutAsJsonAsync("/api/users/me", profile)).StatusCode);
        var updated = await first.GetFromJsonAsync<Profile>("/api/users/me");
        Assert.Equal(profile.name, updated!.Name);
        Assert.Equal(profile.contactEmail, updated.ContactEmail);
        Assert.Equal(session.Email, updated.Email);
        var secondSession = await second.GetFromJsonAsync<Session>("/api/auth/me");
        second.DefaultRequestHeaders.Add("X-CSRF-Token", secondSession!.CsrfToken);
        Assert.Equal(HttpStatusCode.NoContent,
            (await second.PostAsJsonAsync("/api/auth/confirm-adult", new { adultConfirmed = true })).StatusCode);
        Assert.Equal(database + "second@example.test", (await second.GetFromJsonAsync<Profile>("/api/users/me"))!.Email);
        Assert.NotEqual(profile.name, (await second.GetFromJsonAsync<Profile>("/api/users/me"))!.Name);
        await SetBodyConsent(first, true);
        await SetBodyConsent(second, true);
        var evaluation = await first.PostAsJsonAsync("/api/evaluations", new { date = "2025-01-01", weightKg = 70 });
        Assert.Equal(HttpStatusCode.Created, evaluation.StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await second.GetAsync(evaluation.Headers.Location)).StatusCode);
        var edit = await second.PutAsJsonAsync(evaluation.Headers.Location, new { date = "2025-01-01", weightKg = 80 });
        Assert.Equal(HttpStatusCode.NotFound, edit.StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await first.GetAsync(evaluation.Headers.Location)).StatusCode);

        var latestEvaluation = await first.PostAsJsonAsync("/api/evaluations", new { date = "2025-02-01", weightKg = 72 });
        Assert.Equal(HttpStatusCode.Created, latestEvaluation.StatusCode);
        var latest = await first.GetFromJsonAsync<EvaluationResponse[]>("/api/evaluations?limit=1");
        Assert.Equal(new DateOnly(2025, 2, 1), Assert.Single(latest!).Date);
        var all = await first.GetFromJsonAsync<EvaluationResponse[]>("/api/evaluations");
        Assert.Equal(2, all!.Length);
        Assert.Empty((await second.GetFromJsonAsync<EvaluationResponse[]>("/api/evaluations?limit=1"))!);
        Assert.True((await first.GetFromJsonAsync<Session>("/api/auth/me"))!.HasRecordedEvaluation);
        Assert.False((await second.GetFromJsonAsync<Session>("/api/auth/me"))!.HasRecordedEvaluation);
        Assert.Equal(HttpStatusCode.BadRequest, (await first.GetAsync("/api/evaluations?limit=0")).StatusCode);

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
            (await first.PostAsJsonAsync("/api/auth/register", new { name = "Pessoa", email = firstEmail, password, adultConfirmed = true })).StatusCode);

        await AddCsrfAsync(first);
        var token = await RegistrationMailbox.RequestTokenAsync(factory.Services, first, firstEmail);
        using var notRegistered = await first.PostAsJsonAsync("/api/auth/login", new { email = firstEmail, password });
        Assert.Equal(HttpStatusCode.Unauthorized, notRegistered.StatusCode);
        const string completion = "/api/auth/register/complete";
        var noConfirmation = await first.PostAsJsonAsync(completion, new { token, name = "Pessoa", password });
        Assert.Equal(HttpStatusCode.BadRequest, noConfirmation.StatusCode);
        Assert.Equal("adult_confirmation_required", (await noConfirmation.Content.ReadFromJsonAsync<ProfileError>())!.Code);

        using var wrongToken = await first.PostAsJsonAsync(completion,
            new { token = "invalido", name = "Pessoa", password, adultConfirmed = true });
        Assert.Equal(HttpStatusCode.BadRequest, wrongToken.StatusCode);

        var weak = await first.PostAsJsonAsync(completion, new { token, name = "Pessoa", password = "fraca", adultConfirmed = true });
        Assert.Equal(HttpStatusCode.BadRequest, weak.StatusCode);
        Assert.Contains("12 caracteres", (await weak.Content.ReadFromJsonAsync<ApiMessage>())!.Message);
        using var verified = await first.PostAsJsonAsync(completion, new { token, name = "Primeira", password, adultConfirmed = true });
        Assert.Equal(HttpStatusCode.NoContent, verified.StatusCode);

        await RegistrationMailbox.CreateAccountAsync(factory.Services, first, firstEmail.ToUpperInvariant(), "Duplicada", "OutraSenha-2026!");
        await AddCsrfAsync(second);
        await RegistrationMailbox.CreateAccountAsync(factory.Services, second, secondEmail, "Segunda", password);

        using var scope = factory.Services.CreateScope();
        var users = scope.ServiceProvider.GetRequiredService<UserManager<User>>();
        var firstAccount = (await users.FindByEmailAsync(firstEmail))!;
        Assert.True(firstAccount.EmailConfirmed);
        Assert.Equal("Primeira", firstAccount.Name);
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
        await SetBodyConsent(first, true);
        SetCsrf(second, (await second.GetFromJsonAsync<Session>("/api/auth/me"))!.CsrfToken);
        await SetBodyConsent(second, true);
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

    [Fact]
    public async Task Spreadsheet_imports_do_not_require_profile_data_and_profile_photos_are_private()
    {
        var id = Guid.NewGuid().ToString("N");
        using var factory = new WebApplicationFactory<Program>().WithWebHostBuilder(host =>
        {
            host.UseEnvironment("Testing");
            UseTestDatabase(host, id);
        });
        var options = new WebApplicationFactoryClientOptions { BaseAddress = Origin, AllowAutoRedirect = false };
        using var first = factory.CreateClient(options);
        using var second = factory.CreateClient(options);
        const string password = "Senha-Perfil123!";

        async Task SignIn(HttpClient client, string email)
        {
            await AddCsrfAsync(client);
            await RegistrationMailbox.CreateAccountAsync(factory.Services, client, email, "Pessoa", password);
            Assert.Equal(HttpStatusCode.NoContent,
                (await client.PostAsJsonAsync("/api/auth/login", new { email, password })).StatusCode);
            var authenticated = (await client.GetFromJsonAsync<Session>("/api/auth/me"))!;
            Assert.True(authenticated.AdultConfirmed);
            Assert.False(authenticated.OnboardingCompleted);
            SetCsrf(client, authenticated.CsrfToken);
            await SetBodyConsent(client, true);
        }

        await SignIn(first, $"{id}-first@example.test");
        await SignIn(second, $"{id}-second@example.test");
        string[] importRoutes = [
            "/api/evaluations/import/preview", "/api/evaluations/import",
            "/api/DietSpreadsheet/import/preview", "/api/DietSpreadsheet",
            "/api/workouts/import/preview", "/api/workouts/import"
        ];
        foreach (var route in importRoutes)
        {
            using var form = UploadForm([], "import.xlsx");
            using var response = await first.PostAsync(route, form);
            Assert.Contains(response.StatusCode, new[] { HttpStatusCode.BadRequest, HttpStatusCode.OK });
        }

        using var savedProfile = await first.PutAsJsonAsync("/api/users/me",
            new { name = "Pessoa", weightKg = 72.5m });
        Assert.Equal(HttpStatusCode.OK, savedProfile.StatusCode);
        Assert.True((await first.GetFromJsonAsync<Session>("/api/auth/me"))!.OnboardingCompleted);
        Assert.Equal(72.5m, (await first.GetFromJsonAsync<Profile>("/api/users/me"))!.WeightKg);
        var completed = new { name = "Pessoa", sex = "other", heightM = 1.75m,
            weightKg = 72.5m, contactEmail = "contato@example.test", fitnessGoal = "reduce-body-fat" };
        for (var attempt = 0; attempt < 2; attempt++)
        {
            using var update = await first.PutAsJsonAsync("/api/users/me", completed);
            Assert.Equal(HttpStatusCode.OK, update.StatusCode);
        }
        var firstProfile = await first.GetFromJsonAsync<Profile>("/api/users/me");
        Assert.Equal(completed.contactEmail, firstProfile!.ContactEmail);
        Assert.Equal($"{id}-first@example.test", firstProfile.Email);
        Assert.Equal(completed.weightKg, firstProfile.WeightKg);
        Assert.Equal(completed.fitnessGoal, firstProfile.FitnessGoal);
        var beforeImport = (await first.GetFromJsonAsync<Session>("/api/auth/me"))!;
        Assert.False(beforeImport.MeasurementsImported);
        Assert.False(beforeImport.HasRecordedEvaluation);
        Assert.False(beforeImport.HasActiveDiet);
        Assert.False(beforeImport.WorkoutsImported);

        using var workbook = new XLWorkbook();
        var sheet = workbook.Worksheets.Add("Avaliações");
        string[] headers = ["Data", "Peso (kg)", "Gordura corporal (%)", "Massa muscular (kg)", "Cintura (cm)",
            "IMC", "Metabolismo basal (kcal)"];
        for (var index = 0; index < headers.Length; index++)
            sheet.Cell(1, index + 1).Value = headers[index];
        sheet.Cell("A2").Value = DateTime.Today;
        sheet.Cell("B2").Value = 73;
        sheet.Cell("C2").Value = 20;
        sheet.Cell("H1").Value = "Idade (anos)";
        sheet.Cell("H2").Value = 35;
        using var spreadsheet = new MemoryStream();
        workbook.SaveAs(spreadsheet);
        using var importForm = UploadForm(spreadsheet.ToArray(), "avaliacoes.xlsx");
        Assert.Equal(HttpStatusCode.Created, (await first.PostAsync("/api/evaluations/import", importForm)).StatusCode);
        var afterImport = (await first.GetFromJsonAsync<Session>("/api/auth/me"))!;
        Assert.True(afterImport.MeasurementsImported);
        Assert.True(afterImport.HasRecordedEvaluation);
        Assert.Equal(35, Assert.Single((await first.GetFromJsonAsync<EvaluationResponse[]>("/api/evaluations"))!).AgeYears);
        Assert.Equal(73m, (await first.GetFromJsonAsync<Profile>("/api/users/me"))!.WeightKg);

        using var duplicateForm = UploadForm(spreadsheet.ToArray(), "avaliacoes.xlsx");
        Assert.Equal(HttpStatusCode.Conflict, (await first.PostAsync("/api/evaluations/import", duplicateForm)).StatusCode);
        Assert.False((await second.GetFromJsonAsync<Session>("/api/auth/me"))!.MeasurementsImported);
        Assert.Null((await second.GetFromJsonAsync<Profile>("/api/users/me"))!.FitnessGoal);
        using var invalidGoal = await first.PutAsJsonAsync("/api/users/me", new { name = "Pessoa", fitnessGoal = "unknown" });
        Assert.Equal(HttpStatusCode.BadRequest, invalidGoal.StatusCode);
        Assert.True((await first.GetFromJsonAsync<Session>("/api/auth/me"))!.OnboardingCompleted);
        Assert.False((await second.GetFromJsonAsync<Session>("/api/auth/me"))!.OnboardingCompleted);
        foreach (var route in importRoutes.Where(route => !route.StartsWith("/api/evaluations/", StringComparison.Ordinal)))
        {
            using var form = UploadForm([], "import.xlsx");
            using var response = await first.PostAsync(route, form);
            Assert.Contains(response.StatusCode, new[] { HttpStatusCode.BadRequest, HttpStatusCode.OK });
        }

        using var invalidPhoto = UploadForm("<svg/>"u8.ToArray(), "foto.png");
        Assert.Equal(HttpStatusCode.BadRequest, (await first.PutAsync("/api/users/me/photo", invalidPhoto)).StatusCode);
        using var malformedPhoto = UploadForm([255, 216, 255], "foto.jpg");
        Assert.Equal(HttpStatusCode.BadRequest, (await first.PutAsync("/api/users/me/photo", malformedPhoto)).StatusCode);
        var png = Convert.FromBase64String("iVBORw0KGgoAAAANSUhEUgAAAAEAAAABCAQAAAC1HAwCAAAAC0lEQVR42mP8/x8AAwMCAO+aB9sAAAAASUVORK5CYII=");
        using var photoForm = UploadForm(png, "perfil.png");
        using var savedPhoto = await first.PutAsync("/api/users/me/photo", photoForm);
        Assert.Equal(HttpStatusCode.OK, savedPhoto.StatusCode);
        var photo = (await savedPhoto.Content.ReadFromJsonAsync<Avatar>())!;
        Assert.Equal(photo.AvatarUrl, (await first.GetFromJsonAsync<Session>("/api/auth/me"))!.AvatarUrl);
        using var ownPhoto = await first.GetAsync(photo.AvatarUrl);
        Assert.Equal("image/png", ownPhoto.Content.Headers.ContentType?.MediaType);
        Assert.Equal("nosniff", Assert.Single(ownPhoto.Headers.GetValues("X-Content-Type-Options")));
        Assert.Equal(HttpStatusCode.NotFound, (await second.GetAsync(photo.AvatarUrl)).StatusCode);

        using var replacement = UploadForm(png, "outra.png");
        using var replacedPhoto = await first.PutAsync("/api/users/me/photo", replacement);
        Assert.Equal(HttpStatusCode.OK, replacedPhoto.StatusCode);
        Assert.NotEqual(photo.AvatarUrl, (await replacedPhoto.Content.ReadFromJsonAsync<Avatar>())!.AvatarUrl);

        const string importRoute = "/api/evaluations/import/preview";
        using var blockedForm = UploadForm([], "import.xlsx");
        using var blocked = await first.PostAsync(importRoute, blockedForm);
        Assert.Equal(HttpStatusCode.TooManyRequests, blocked.StatusCode);

        using var otherForm = UploadForm([], "import.xlsx");
        using var otherResponse = await second.PostAsync(importRoute, otherForm);
        Assert.Equal(HttpStatusCode.OK, otherResponse.StatusCode);
        Assert.False((await otherResponse.Content.ReadFromJsonAsync<EvaluationImportPreview>())!.IsValid);
    }

    [Fact]
    public async Task Imports_preview_pdf_tables_preserve_empty_cells_and_reject_unrecognized_pages()
    {
        var id = Guid.NewGuid().ToString("N");
        using var factory = new WebApplicationFactory<Program>().WithWebHostBuilder(host =>
        {
            host.UseEnvironment("Testing");
            UseTestDatabase(host, id, ignoreInMemoryTransactions: true);
        });
        using var client = factory.CreateClient(new() { BaseAddress = Origin, AllowAutoRedirect = false });
        var email = $"{id}@example.test";
        const string password = "Senha-Perfil123!";
        await AddCsrfAsync(client);
        await RegistrationMailbox.CreateAccountAsync(factory.Services, client, email, "Pessoa", password);
        Assert.Equal(HttpStatusCode.NoContent,
            (await client.PostAsJsonAsync("/api/auth/login", new { email, password })).StatusCode);
        var session = (await client.GetFromJsonAsync<Session>("/api/auth/me"))!;
        SetCsrf(client, session.CsrfToken);
        await SetBodyConsent(client, true);
        using var profile = await client.PutAsJsonAsync("/api/users/me",
            new { name = "Pessoa" });
        Assert.Equal(HttpStatusCode.OK, profile.StatusCode);

        async Task<JsonElement> Preview(string url, byte[] bytes, string filename = "import.PDF")
        {
            using var form = UploadForm(bytes, filename);
            using var response = await client.PostAsync(url, form);
            var body = await response.Content.ReadAsStringAsync();
            Assert.True(response.IsSuccessStatusCode, body);
            return JsonSerializer.Deserialize<JsonElement>(body);
        }

        const string evaluationPreview = "/api/evaluations/import/preview";
        string[] headers = ["Data", "Peso (kg)", "Gordura corporal (%)", "Massa muscular (kg)",
            "Cintura (cm)", "IMC", "Metabolismo basal (kcal)"];
        string[] january = ["17/01/2025", "72,4", "", "30,5", "", "", "1600"];
        string[] february = ["17/02/2025", "71,4"];
        var evaluations = PdfTables([headers, january], [headers, february]);
        var evaluation = await Preview(evaluationPreview, evaluations);
        Assert.True(evaluation.GetProperty("isValid").GetBoolean(), evaluation.ToString());
        Assert.Equal(2, evaluation.GetProperty("items").GetArrayLength());
        var first = evaluation.GetProperty("items")[0].GetProperty("evaluation");
        Assert.Equal(72.4m, first.GetProperty("weightKg").GetDecimal());
        Assert.Equal(30.5m, first.GetProperty("muscleMassKg").GetDecimal());
        Assert.Equal(JsonValueKind.Null, first.GetProperty("bodyFatPct").ValueKind);

        var badPage = await Preview(evaluationPreview, PdfTables([headers, january], []));
        Assert.False(badPage.GetProperty("isValid").GetBoolean());
        Assert.Contains("página 2", badPage.GetProperty("errors")[0].GetProperty("message").GetString());

        using var xlsx = new XLWorkbook();
        var evaluationSheet = xlsx.AddWorksheet("Avaliações");
        for (var i = 0; i < headers.Length; i++)
            evaluationSheet.Cell(1, i + 1).SetValue(headers[i]);
        evaluationSheet.Cell(2, 1).SetValue(january[0]);
        evaluationSheet.Cell(2, 2).SetValue(72.4);
        using var xlsxBytes = new MemoryStream();
        xlsx.SaveAs(xlsxBytes);
        Assert.True((await Preview(evaluationPreview, xlsxBytes.ToArray(), "avaliacoes.xlsx")).GetProperty("isValid").GetBoolean());

        var dietPdf = PdfTables(
            [["Campo", "Valor"], ["Objetivo", "Ganho de massa"], ["Calorias diárias (kcal)", "2400"]],
            [["Refeição", "Horário", "Alimento"], ["Almoço", "12:30", "Arroz integral"]]);
        var diet = await Preview("/api/DietSpreadsheet/import/preview", dietPdf);
        Assert.True(diet.GetProperty("isValid").GetBoolean(), diet.ToString());
        Assert.Equal(2400, diet.GetProperty("dailyCalories").GetInt32());

        var workoutPdf = PdfTables(
            [["Nome do treino", "Foco"], ["Treino A", "Peito e tríceps"]],
            [["Treino", "Exercício", "Tipo", "Séries", "Repetições", "Descanso (segundos)", "Duração (minutos)",
                "Distância (km)", "Velocidade (km/h)", "Inclinação (%)", "Ordem"],
             ["Treino A", "Supino reto", "Strength", "3", "8-10", "90", "", "", "", "", "1"]]);
        var workout = await Preview("/api/workouts/import/preview", workoutPdf);
        Assert.True(workout.GetProperty("isValid").GetBoolean(), workout.ToString());
        Assert.Equal(1, workout.GetProperty("totalExercises").GetInt32());

        using var upload = UploadForm(evaluations, "avaliacoes.pdf");
        using var saved = await client.PostAsync("/api/evaluations/import", upload);
        Assert.Equal(HttpStatusCode.Created, saved.StatusCode);

        using var dietUpload = UploadForm(dietPdf, "dieta.pdf");
        using var savedDiet = await client.PostAsync("/api/DietSpreadsheet", dietUpload);
        Assert.Equal(HttpStatusCode.Created, savedDiet.StatusCode);

        using var workoutUpload = UploadForm(workoutPdf, "treino.pdf");
        using var savedWorkout = await client.PostAsync("/api/workouts/import", workoutUpload);
        Assert.Equal(HttpStatusCode.OK, savedWorkout.StatusCode);

        using var fakePdf = UploadForm("não é PDF"u8.ToArray(), "fake.pdf");
        using var rejected = await client.PostAsync("/api/workouts/import", fakePdf);
        Assert.Equal(HttpStatusCode.BadRequest, rejected.StatusCode);
    }

    private static byte[] PdfTables(params string[][][] tables)
    {
        var document = new PdfDocumentBuilder();
        var font = document.AddStandard14Font(Standard14Font.Helvetica);
        foreach (var table in tables)
        {
            var page = document.AddPage(PageSize.A3, isPortrait: false);
            for (var row = 0; row < table.Length; row++)
            {
                for (var column = 0; column < table[row].Length; column++)
                {
                    // A fonte PDF padrão usada na fixture só escreve o subconjunto ASCII.
                    var cell = string.Concat(table[row][column].Normalize(NormalizationForm.FormD)
                        .Where(char.IsAscii));
                    if (cell.Length > 0)
                        page.AddText(cell, 8, new PdfPoint(36 + column * 100, 780 - row * 20), font);
                }
            }
        }
        return document.Build();
    }

    [Fact]
    public async Task Personal_data_requires_a_recent_login_even_when_the_session_is_still_valid()
    {
        var id = Guid.NewGuid().ToString("N");
        using var factory = new WebApplicationFactory<Program>().WithWebHostBuilder(host =>
        {
            host.UseEnvironment("Testing");
            UseTestDatabase(host, id);
            host.ConfigureServices(services => services.ConfigureApplicationCookie(options =>
            {
                options.Events.OnSigningIn = context =>
                {
                    context.Properties.SetString("ritmado_signed_in_at",
                        DateTimeOffset.UtcNow.AddMinutes(-11).ToUnixTimeSeconds().ToString());
                    return Task.CompletedTask;
                };
            }));
        });
        using var client = await CreateSignedInClient(factory, id);
        using var export = await client.GetAsync("/api/users/me/export");
        Assert.Equal(HttpStatusCode.Forbidden, export.StatusCode);
        Assert.Equal("recent_login_required", (await export.Content.ReadFromJsonAsync<ProfileError>())!.Code);
        using var request = new HttpRequestMessage(HttpMethod.Delete, "/api/users/me")
        {
            Content = JsonContent.Create(new { confirmation = "EXCLUIR" })
        };
        using var delete = await client.SendAsync(request);
        Assert.Equal(HttpStatusCode.Forbidden, delete.StatusCode);
        Assert.Equal("recent_login_required", (await delete.Content.ReadFromJsonAsync<ProfileError>())!.Code);
        Assert.Equal(HttpStatusCode.OK, (await client.GetAsync("/api/users/me")).StatusCode);
    }

    [Fact]
    public async Task Import_limits_apply_to_all_previews_and_writes_before_processing_data()
    {
        var id = Guid.NewGuid().ToString("N");
        using var factory = new WebApplicationFactory<Program>().WithWebHostBuilder(host =>
        {
            host.UseEnvironment("Testing");
            UseTestDatabase(host, id, ignoreInMemoryTransactions: true);
        });
        using var client = await CreateSignedInClient(factory, id);
        await SetBodyConsent(client, true);
        foreach (var (template, preview) in new[]
        {
            ("/api/DietSpreadsheet/template", "/api/DietSpreadsheet/import/preview"),
            ("/api/workouts/export/template", "/api/workouts/import/preview")
        })
        {
            using var sample = UploadForm(await client.GetByteArrayAsync(template), "modelo.xlsx");
            using var result = await client.PostAsync(preview, sample);
            result.EnsureSuccessStatusCode();
            Assert.True((await result.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("isValid").GetBoolean());
        }

        using var workbook = new XLWorkbook();
        var sheet = workbook.AddWorksheet("Dados");
        sheet.Cell("A1002").SetValue("Fim");
        using var rows = new MemoryStream();
        workbook.SaveAs(rows);
        foreach (var route in new[] { "/api/evaluations/import/preview", "/api/evaluations/import",
            "/api/DietSpreadsheet/import/preview", "/api/DietSpreadsheet",
            "/api/workouts/import/preview", "/api/workouts/import" })
        {
            using var form = UploadForm(rows.ToArray(), "dados.xlsx");
            using var response = await client.PostAsync(route, form);
            var expected = route == "/api/evaluations/import/preview" ? HttpStatusCode.OK : HttpStatusCode.BadRequest;
            Assert.Equal(expected, response.StatusCode);
            Assert.Contains("1.000", await response.Content.ReadAsStringAsync());
        }

        sheet.Clear();
        for (var row = 1; row <= 501; row++)
            for (var column = 1; column <= 50; column++)
                sheet.Cell(row, column).SetValue(row);
        using var cells = new MemoryStream();
        workbook.SaveAs(cells);
        using var cellUpload = UploadForm(cells.ToArray(), "celulas.xlsx");
        using var cellResponse = await client.PostAsync("/api/workouts/import/preview", cellUpload);
        Assert.Equal(HttpStatusCode.BadRequest, cellResponse.StatusCode);
        Assert.Contains("25.000", await cellResponse.Content.ReadAsStringAsync());

        using var parts = new MemoryStream();
        using (var zip = new ZipArchive(parts, ZipArchiveMode.Create, leaveOpen: true))
        {
            var block = new byte[1024 * 1024];
            for (var index = 0; index < 21; index++)
            {
                using var part = zip.CreateEntry($"media/{index}.bin").Open();
                part.Write(block);
            }
        }
        using var sizeUpload = UploadForm(parts.ToArray(), "tamanho.xlsx");
        using var sizeResponse = await client.PostAsync("/api/DietSpreadsheet/import/preview", sizeUpload);
        Assert.Equal(HttpStatusCode.BadRequest, sizeResponse.StatusCode);
        Assert.Contains("20 MB", await sizeResponse.Content.ReadAsStringAsync());
    }

    private static async Task<HttpClient> CreateSignedInClient(WebApplicationFactory<Program> factory, string id)
    {
        var client = factory.CreateClient(new() { BaseAddress = Origin, AllowAutoRedirect = false });
        await AddCsrfAsync(client);
        var account = new { name = "Pessoa", email = $"{id}@example.test", password = "Senha-Perfil123!", adultConfirmed = true };
        await RegistrationMailbox.CreateAccountAsync(factory.Services, client, account.email, account.name, account.password);
        Assert.Equal(HttpStatusCode.NoContent, (await client.PostAsJsonAsync("/api/auth/login", account)).StatusCode);
        SetCsrf(client, (await client.GetFromJsonAsync<Session>("/api/auth/me"))!.CsrfToken);
        return client;
    }

    [Fact]
    public async Task Slow_imports_receive_a_timeout_instead_of_saving_data()
    {
        var id = Guid.NewGuid().ToString("N");
        using var factory = new WebApplicationFactory<Program>().WithWebHostBuilder(host =>
        {
            host.UseEnvironment("Testing");
            UseTestDatabase(host, id);
            host.ConfigureServices(services =>
            {
                services.PostConfigure<RequestTimeoutOptions>(options =>
                {
                    var policy = options.Policies["spreadsheet-imports"];
                    Assert.Equal(TimeSpan.FromSeconds(15), policy.Timeout);
                    options.AddPolicy("spreadsheet-imports", new RequestTimeoutPolicy
                    {
                        Timeout = TimeSpan.FromMilliseconds(150),
                        TimeoutStatusCode = policy.TimeoutStatusCode,
                        WriteTimeoutResponse = policy.WriteTimeoutResponse
                    });
                });
                services.Configure<MvcOptions>(options => options.Filters.Add(new SlowImportFilter()));
            });
        });
        using var client = await CreateSignedInClient(factory, id);
        using var file = UploadForm([], "teste.xlsx");
        await SetBodyConsent(client, true);
        using var response = await client.PostAsync("/api/evaluations/import", file);
        Assert.Equal(HttpStatusCode.GatewayTimeout, response.StatusCode);
        Assert.Contains("15 segundos", (await response.Content.ReadFromJsonAsync<ApiMessage>())!.Message);
        Assert.Empty((await client.GetFromJsonAsync<EvaluationResponse[]>("/api/evaluations"))!);
    }

    private sealed class SlowImportFilter : IAsyncActionFilter
    {
        public async Task OnActionExecutionAsync(ActionExecutingContext context, ActionExecutionDelegate next)
        {
            if (context.HttpContext.Request.Path == "/api/evaluations/import")
                await Task.Delay(TimeSpan.FromSeconds(2), context.HttpContext.RequestAborted);
            await next();
        }
    }

    private static MultipartFormDataContent UploadForm(byte[] bytes, string filename)
    {
        var form = new MultipartFormDataContent();
        form.Add(new ByteArrayContent(bytes), "file", filename);
        return form;
    }

    [Theory]
    [InlineData("male", 1.80, 80, 85, 37, null, "mesomorfo", 18.87, 64.90, 15.10, 2037)]
    [InlineData("female", 1.65, 65, 75, 34, 100, "ectomorfo", 28.94, 46.19, 18.81, 1564)]
    public async Task Evaluation_estimates_missing_composition_and_preserves_measured_values(
        string sex, double height, int weight, int waist, int neck, int? hip, string bodyType,
        double fatPercent, double leanMass, double fatMass, int basal)
    {
        var id = Guid.NewGuid().ToString("N");
        using var factory = new WebApplicationFactory<Program>().WithWebHostBuilder(host =>
        {
            host.UseEnvironment("Testing");
            UseTestDatabase(host, id);
        });
        using var client = factory.CreateClient(new WebApplicationFactoryClientOptions { BaseAddress = Origin });
        await AddCsrfAsync(client);
        var credentials = new { name = "Pessoa", email = $"{id}@example.test", password = "Senha-Perfil123!", adultConfirmed = true };
        await RegistrationMailbox.CreateAccountAsync(factory.Services, client, credentials.email, credentials.name, credentials.password);
        Assert.Equal(HttpStatusCode.NoContent, (await client.PostAsJsonAsync("/api/auth/login", credentials)).StatusCode);
        SetCsrf(client, (await client.GetFromJsonAsync<Session>("/api/auth/me"))!.CsrfToken);
        await SetBodyConsent(client, true);
        Assert.Equal(HttpStatusCode.OK, (await client.PutAsJsonAsync("/api/users/me",
            new { name = "Pessoa", sex, heightM = height })).StatusCode);

        var request = new SaveEvaluationRequest
        {
            Date = new DateOnly(2025, 7, 1), WeightKg = weight, WaistCm = waist, NeckCm = neck, HipCm = hip,
            LeftCalfCm = 32.25m, BodyType = bodyType, AgeYears = 35
        };
        using var created = await client.PostAsJsonAsync("/api/evaluations", request);
        Assert.Equal(HttpStatusCode.Created, created.StatusCode);
        var assessment = (await created.Content.ReadFromJsonAsync<EvaluationResponse>())!;
        Assert.Equal((decimal)fatPercent, assessment.BodyFatPct);
        Assert.Equal((decimal)leanMass, assessment.LeanMassKg);
        Assert.Equal((decimal)fatMass, assessment.FatMassKg);
        Assert.Equal(basal, assessment.BasalMetabolism);
        Assert.Equal(35, assessment.AgeYears);
        Assert.Equal(32.25m, assessment.LeftCalfCm);
        Assert.Equal(4, assessment.EstimatedFields.Count);
        var summary = (await client.GetFromJsonAsync<EvaluationSummaryResponse>("/api/evaluations/summary"))!;
        Assert.Equal((decimal)fatPercent, summary.BodyFat!.Value);

        request.BodyFatPct = 22m;
        request.FatMassKg = 12m;
        request.BasalMetabolism = 1740;
        using var revised = await client.PutAsJsonAsync($"/api/evaluations/{assessment.Id}", request);
        Assert.Equal(HttpStatusCode.OK, revised.StatusCode);
        var measured = (await client.GetFromJsonAsync<EvaluationResponse>($"/api/evaluations/{assessment.Id}"))!;
        Assert.Equal(22m, measured.BodyFatPct);
        Assert.Equal(12m, measured.FatMassKg);
        Assert.Equal(weight - 12m, measured.LeanMassKg);
        Assert.Equal(1740, measured.BasalMetabolism);
        Assert.Equal("leanMassKg", Assert.Single(measured.EstimatedFields));
    }

    [Fact]
    public async Task Account_data_stays_isolated_across_access_correction_export_and_deletion()
    {
        var testId = Guid.NewGuid().ToString("N");
        var email = $"titular-{testId}@example.test";
        var otherEmail = $"outra-{testId}@example.test";
        using var factory = new WebApplicationFactory<Program>().WithWebHostBuilder(host =>
        {
            host.UseEnvironment("Testing");
            UseTestDatabase(host, testId);
        });
        var options = new WebApplicationFactoryClientOptions { BaseAddress = Origin };
        using var owner = factory.CreateClient(options);
        using var other = factory.CreateClient(options);

        await SignInAsync(owner, "Titular fictício", email);
        await SignInAsync(other, "Outra pessoa fictícia", otherEmail);
        var profile = await owner.GetFromJsonAsync<Profile>("/api/users/me");
        Assert.Equal(email, profile!.Email);

        using var correction = await owner.PutAsJsonAsync("/api/users/me", new { name = "Titular corrigido" });
        Assert.Equal(HttpStatusCode.OK, correction.StatusCode);
        Assert.Equal("Titular corrigido", (await owner.GetFromJsonAsync<Profile>("/api/users/me"))!.Name);
        Assert.Equal("Outra pessoa fictícia", (await other.GetFromJsonAsync<Profile>("/api/users/me"))!.Name);

        using var export = await owner.GetAsync("/api/users/me/export");
        Assert.Equal(HttpStatusCode.OK, export.StatusCode);
        Assert.Equal("application/zip", export.Content.Headers.ContentType?.MediaType);
        using var archive = new ZipArchive(await export.Content.ReadAsStreamAsync());
        using var exportedProfile = archive.GetEntry("perfil.json")!.Open();
        using var profileJson = await JsonDocument.ParseAsync(exportedProfile);
        Assert.Equal(email, profileJson.RootElement.GetProperty("email").GetString());
        Assert.Equal("Titular corrigido", profileJson.RootElement.GetProperty("name").GetString());
        Assert.False(profileJson.RootElement.TryGetProperty("passwordHash", out _));
        Assert.False(profileJson.RootElement.TryGetProperty("professionalCode", out _));

        using var invalidRequest = new HttpRequestMessage(HttpMethod.Delete, "/api/users/me")
        {
            Content = JsonContent.Create(new { confirmation = "INCORRETA" })
        };
        using var rejected = await other.SendAsync(invalidRequest);
        Assert.Equal(HttpStatusCode.BadRequest, rejected.StatusCode);

        using var scope = factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<ApiContext>();
        // A exclusão usa transação, bloqueio de linha e chaves estrangeiras do PostgreSQL.
        if (!db.Database.IsRelational()) return;

        using var deleteRequest = new HttpRequestMessage(HttpMethod.Delete, "/api/users/me")
        {
            Content = JsonContent.Create(new { confirmation = "EXCLUIR" })
        };
        using var deleted = await owner.SendAsync(deleteRequest);
        Assert.Equal(HttpStatusCode.NoContent, deleted.StatusCode);
        Assert.False(await db.Users.AnyAsync(user => user.Email == email));
        Assert.True(await db.Users.AnyAsync(user => user.Email == otherEmail));
        using var deletedSession = await owner.GetAsync("/api/auth/me");
        Assert.Equal(HttpStatusCode.Unauthorized, deletedSession.StatusCode);
        Assert.Equal(otherEmail, (await other.GetFromJsonAsync<Profile>("/api/users/me"))!.Email);

        async Task SignInAsync(HttpClient client, string name, string address)
        {
            await AddCsrfAsync(client);
            const string password = "Senha-Perfil123!";
            await RegistrationMailbox.CreateAccountAsync(factory.Services, client, address, name, password);
            using var login = await client.PostAsJsonAsync("/api/auth/login", new { email = address, password });
            Assert.Equal(HttpStatusCode.NoContent, login.StatusCode);
            SetCsrf(client, (await client.GetFromJsonAsync<Session>("/api/auth/me"))!.CsrfToken);
        }
    }

    [Fact]
    public async Task Professional_invites_are_bound_to_the_recipient_scope_and_revocation()
    {
        var testId = Guid.NewGuid().ToString("N");
        using var factory = new WebApplicationFactory<Program>().WithWebHostBuilder(host =>
        {
            host.UseEnvironment("Testing");
            UseTestDatabase(host, testId);
        });
        var options = new WebApplicationFactoryClientOptions { BaseAddress = Origin };
        using var owner = factory.CreateClient(options);
        using var professional = factory.CreateClient(options);
        using var outsider = factory.CreateClient(options);

        async Task Authenticate(HttpClient client, string prefix)
        {
            await AddCsrfAsync(client);
            var credentials = new { name = prefix, email = $"{prefix}-{testId}@example.test",
                password = "Senha-Perfil123!", adultConfirmed = true };
            await RegistrationMailbox.CreateAccountAsync(factory.Services, client, credentials.email, credentials.name, credentials.password);
            Assert.Equal(HttpStatusCode.NoContent, (await client.PostAsJsonAsync("/api/auth/login", credentials)).StatusCode);
            SetCsrf(client, (await client.GetFromJsonAsync<Session>("/api/auth/me"))!.CsrfToken);
        }

        await Authenticate(owner, "Titular");
        await Authenticate(professional, "Profissional");
        await Authenticate(outsider, "Visitante");

        using var codeResponse = await professional.PostAsync("/api/professional/code", null);
        var code = (await codeResponse.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("code").GetGuid();
        Assert.Equal(HttpStatusCode.NoContent, (await owner.PostAsJsonAsync("/api/professional/invite", new { code, scope = 1 })).StatusCode);
        var memberships = await owner.GetFromJsonAsync<JsonElement>("/api/professional");
        var link = memberships.GetProperty("links")[0].GetProperty("id").GetGuid();
        var path = $"/api/professional/{link}";
        var outsiderAccess = await outsider.GetFromJsonAsync<JsonElement>("/api/professional");
        Assert.Empty(outsiderAccess.GetProperty("links").EnumerateArray());
        Assert.Equal(HttpStatusCode.NotFound, (await outsider.PostAsync(path + "/accept", null)).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await owner.PostAsync(path + "/accept", null)).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await outsider.DeleteAsync(path)).StatusCode);

        using var pendingFile = UploadForm([], "dieta.xlsx");
        Assert.Equal(HttpStatusCode.NotFound, (await professional.PostAsync(path + "/diet/import/preview", pendingFile)).StatusCode);
        Assert.Equal(HttpStatusCode.NoContent, (await professional.PostAsync(path + "/accept", null)).StatusCode);
        using var wrongScopeFile = UploadForm([], "treino.xlsx");
        Assert.Equal(HttpStatusCode.NotFound, (await professional.PostAsync(path + "/workout/import/preview", wrongScopeFile)).StatusCode);
        using var allowedFile = UploadForm([], "dieta.xlsx");
        Assert.Equal(HttpStatusCode.BadRequest, (await professional.PostAsync(path + "/diet/import/preview", allowedFile)).StatusCode);
        using var outsiderWrite = UploadForm([], "dieta.xlsx");
        Assert.Equal(HttpStatusCode.NotFound, (await outsider.PostAsync(path + "/diet/import", outsiderWrite)).StatusCode);
        Assert.Equal(HttpStatusCode.NoContent, (await owner.DeleteAsync(path)).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await professional.PostAsync(path + "/accept", null)).StatusCode);
        using var revokedWrite = UploadForm([], "dieta.xlsx");
        Assert.Equal(HttpStatusCode.NotFound, (await professional.PostAsync(path + "/diet/import", revokedWrite)).StatusCode);
        using var revokedFile = UploadForm([], "dieta.xlsx");
        Assert.Equal(HttpStatusCode.NotFound, (await professional.PostAsync(path + "/diet/import/preview", revokedFile)).StatusCode);
    }

    private static async Task SetBodyConsent(HttpClient client, bool granted)
    {
        using var result = await client.PutAsJsonAsync("/api/users/me/body-consent", new { version = "corporal-v1", granted });
        Assert.Equal(HttpStatusCode.NoContent, result.StatusCode);
    }

    [Fact]
    public void Body_consent_migration_matches_the_postgres_model()
    {
        AppContext.SetSwitch("Npgsql.EnableLegacyTimestampBehavior", true);
        using var db = new ApiContext(new DbContextOptionsBuilder<ApiContext>()
            .UseNpgsql("Host=unused").UseSnakeCaseNamingConvention().Options);
        Assert.False(db.Database.HasPendingModelChanges());
        var script = db.GetService<Microsoft.EntityFrameworkCore.Migrations.IMigrator>()
            .GenerateScript("20261215180015_AddProfessionalAccess", "20261222132620_AddBodyConsent");
        Assert.Contains("CREATE TABLE public.body_consent_decisions", script);
        Assert.Contains("ON DELETE CASCADE", script);
    }

    [Fact]
    public async Task Body_consent_is_optional_versioned_and_revocable_without_losing_export()
    {
        var id = Guid.NewGuid().ToString("N");
        using var factory = new WebApplicationFactory<Program>().WithWebHostBuilder(host =>
        {
            host.UseEnvironment("Testing");
            UseTestDatabase(host, id);
        });
        using var client = await CreateSignedInClient(factory, id);
        var measurement = new { name = "Teste", weightKg = 71 };
        Assert.Equal(HttpStatusCode.BadRequest, (await client.PutAsJsonAsync("/api/users/me/body-consent",
            new { version = "obsoleta", granted = true })).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await client.PutAsJsonAsync("/api/users/me", measurement)).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await client.PostAsync("/api/evaluations/import/preview", null)).StatusCode);
        await SetBodyConsent(client, true);
        await SetBodyConsent(client, true);
        Assert.Equal(HttpStatusCode.OK, (await client.PutAsJsonAsync("/api/users/me", measurement)).StatusCode);
        await SetBodyConsent(client, false);
        Assert.Equal(HttpStatusCode.Forbidden, (await client.GetAsync("/api/body-analysis")).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await client.GetAsync("/api/evaluations")).StatusCode);
        Assert.Null((await client.GetFromJsonAsync<Profile>("/api/users/me"))!.WeightKg);
        Assert.Equal(HttpStatusCode.OK, (await client.PutAsJsonAsync("/api/users/me", new { name = "Alterado" })).StatusCode);
        using var zip = new ZipArchive(await client.GetStreamAsync("/api/users/me/export"));
        using var decisions = await JsonDocument.ParseAsync(zip.GetEntry("consentimento-corporal.json")!.Open());
        Assert.Equal(new[] { true, false }, decisions.RootElement.EnumerateArray().Select(d => d.GetProperty("granted").GetBoolean()));
        using var history = await JsonDocument.ParseAsync(zip.GetEntry("avaliacoes.json")!.Open());
        Assert.Equal(71m, history.RootElement[0].GetProperty("weightKg").GetDecimal());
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

    private static void UseTestDatabase(IWebHostBuilder host, string database, bool ignoreInMemoryTransactions = false)
    {
        RegistrationMailbox.Configure(host);
        var postgres = Environment.GetEnvironmentVariable("FITNESS_TEST_POSTGRES");
        host.UseSetting("ConnectionStrings:DefaultConnection", postgres ?? "Host=unused");
        if (postgres != null) return;

        host.ConfigureServices(services =>
        {
            services.RemoveAll<IDbContextOptionsConfiguration<ApiContext>>();
            services.AddDbContext<ApiContext>(options =>
            {
                options.UseInMemoryDatabase(database);
                if (ignoreInMemoryTransactions)
                    options.ConfigureWarnings(warnings => warnings.Ignore(InMemoryEventId.TransactionIgnoredWarning));
            });
        });
    }

    private sealed record Profile(string Email, string Name, string? ContactEmail, decimal? WeightKg, string? FitnessGoal);
    private sealed record Session(int Id, string Email, string Nome, string[] Roles, string CsrfToken, bool AdultConfirmed,
        string? AvatarUrl, bool OnboardingCompleted, bool MeasurementsImported, bool HasActiveDiet, bool WorkoutsImported, bool HasRecordedEvaluation);
    private sealed record ProfileError(string Code);
    private sealed record Avatar(string AvatarUrl);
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
