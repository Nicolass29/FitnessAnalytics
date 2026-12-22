using System.ComponentModel.DataAnnotations;
using System.Security.Claims;
using FitnessAnalytics.Server.Authentication;
using FitnessAnalytics.Server.Data;
using FitnessAnalytics.Server.Middleware;
using FitnessAnalytics.Server.Models;
using FitnessAnalytics.Server.Services;
using Microsoft.AspNetCore.Antiforgery;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Google;
using Microsoft.AspNetCore.Authentication.OpenIdConnect;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.AspNetCore.WebUtilities;
using Microsoft.EntityFrameworkCore;
using Npgsql;

namespace FitnessAnalytics.Server.Controllers;

[ApiController]
[Authorize]
[Route("api/auth")]
public sealed class AuthController(
    UserManager<User> users,
    SignInManager<User> signIn,
    ApiContext db,
    IAntiforgery antiforgery,
    GoogleAccounts googleAccounts,
    PilotAccess pilot,
    RegistrationEmail registrationEmail,
    LoginProvider? provider = null,
    GoogleLoginConfiguration? google = null) : ControllerBase
{
    private const string DefaultSignedInPath = "/dashboard";

    [AllowAnonymous, HttpGet("csrf")]
    public IActionResult Csrf() => Ok(new { csrfToken = antiforgery.GetAndStoreTokens(HttpContext).RequestToken });

    [AllowAnonymous, HttpGet("providers")]
    public IActionResult Providers() => Ok(new
    {
        externalLoginAvailable = provider is not null,
        googleLoginAvailable = google is not null,
        pilot = pilot.Enabled
    });

    [AllowAnonymous, HttpPost("register")]
    [EnableRateLimiting(RequestLimits.Authentication)]
    public async Task<IActionResult> Register(RegisterRequest request, CancellationToken ct)
    {
        if (pilot.Enabled) return PilotSignInRequired();

        // Envia a mesma mensagem para todo endereço válido, sem consultar o cadastro.
        if (!await registrationEmail.SendAsync(request.Email.Trim().ToLowerInvariant(), ct))
            return StatusCode(StatusCodes.Status503ServiceUnavailable, new { message = "O envio de confirmação está indisponível. Tente mais tarde." });

        return Accepted();
    }

    [AllowAnonymous, HttpPost("register/complete")]
    [EnableRateLimiting(RequestLimits.Authentication)]
    public async Task<IActionResult> CompleteRegistration(CompleteRegistrationRequest request, CancellationToken ct)
    {
        if (pilot.Enabled) return PilotSignInRequired();
        if (!request.AdultConfirmed) return AdultConfirmationRequired();

        var email = registrationEmail.ReadEmail(request.Token);
        if (email is null)
            return BadRequest(new { message = "O link é inválido ou expirou. Solicite outro na página Criar conta." });
        var normalizedEmail = users.NormalizeEmail(email);
        if (await db.Users.AnyAsync(u => u.NormalizedEmail == normalizedEmail || u.Email!.ToLower() == email, ct))
            return NoContent();

        var user = new User
        {
            Name = request.Name.Trim(), Email = email, UserName = Guid.NewGuid().ToString("N"),
            EmailConfirmed = true, AdultConfirmedAt = DateTime.UtcNow
        };
        IdentityResult result;
        try
        {
            result = await users.CreateAsync(user, request.Password);
        }
        catch (DbUpdateException error) when (error.InnerException is PostgresException
        {
            SqlState: PostgresErrorCodes.UniqueViolation,
            ConstraintName: "ix_users_email" or "ix_users_normalized_email"
        })
        {
            return NoContent();
        }

        if (result.Succeeded)
            return NoContent();

        if (result.Errors.Any(error => error.Code == nameof(IdentityErrorDescriber.DuplicateEmail)))
            return NoContent();

        return BadRequest(new { message = string.Join(" ", result.Errors.Select(error => error.Description)) });
    }

    [AllowAnonymous, HttpPost("login")]
    [EnableRateLimiting(RequestLimits.Authentication)]
    public async Task<IActionResult> Login(LoginRequest request)
    {
        if (pilot.Enabled) return PilotSignInRequired();

        var user = await users.FindByEmailAsync(request.Email.Trim());
        if (user?.PasswordHash is not null)
        {
            var result = await signIn.PasswordSignInAsync(user, request.Password, isPersistent: false, lockoutOnFailure: true);
            if (result.Succeeded) return NoContent();
        }

        return Unauthorized(new { message = "E-mail ou senha inválidos. Após várias tentativas, aguarde 15 minutos antes de tentar novamente." });
    }

    [AllowPendingAdultConfirmation, HttpPost("logout")]
    public async Task<IActionResult> Logout()
    {
        var session = await HttpContext.AuthenticateAsync(IdentityConstants.ApplicationScheme);
        await signIn.SignOutAsync();
        if (provider is null || session.Properties?.Items.ContainsKey(FitnessAuthentication.ExternalSession) != true)
            return NoContent();

        var redirectUrl = QueryHelpers.AddQueryString(provider.Authority + "/v2/logout",
            new Dictionary<string, string?> { ["client_id"] = provider.ClientId, ["returnTo"] = provider.PublicOrigin + "/" });
        return Ok(new { redirectUrl });
    }

    [AllowPendingAdultConfirmation, HttpPost("confirm-adult")]
    public async Task<IActionResult> ConfirmAdult(ConfirmAdultRequest request, CancellationToken ct)
    {
        if (!request.AdultConfirmed) return AdultConfirmationRequired();
        var user = await users.GetUserAsync(User);
        if (user is null) return Unauthorized();
        if (user.AdultConfirmedAt is null)
        {
            user.AdultConfirmedAt = DateTime.UtcNow;
            await db.SaveChangesAsync(ct);
        }
        return NoContent();
    }

    [AllowPendingAdultConfirmation, HttpGet("me")]
    public async Task<IActionResult> Me()
    {
        var user = await users.GetUserAsync(User);
        if (user is null) return Unauthorized(new { authenticated = false, message = "Entre para continuar." });
        var bodyConsentGranted = await BodyConsent.IsActiveAsync(db, user.Id, HttpContext.RequestAborted);
        var photoVersion = await db.ProfilePhotos.Where(photo => photo.UserId == user.Id)
            .Select(photo => (Guid?)photo.Version).SingleOrDefaultAsync(HttpContext.RequestAborted);
        return Ok(new
        {
            id = user.Id,
            email = user.Email,
            nome = user.Name,
            avatarUrl = photoVersion is Guid version ? ProfilePhoto.Url(version) : user.AvatarUrl,
            adultConfirmed = user.AdultConfirmedAt.HasValue,
            onboardingCompleted = user.OnboardingCompleted,
            bodyConsentGranted,
            bodyConsentVersion = BodyConsent.Version,
            bodyConsentPurpose = BodyConsent.Purpose,
            measurementsImported = bodyConsentGranted && user.MeasurementsImported,
            hasRecordedEvaluation = bodyConsentGranted && await db.BodyEvaluations.AnyAsync(evaluation =>
                evaluation.UserId == user.Id && !evaluation.IsProfileWeightOnly, HttpContext.RequestAborted),
            hasActiveDiet = await db.Diets.AnyAsync(diet => diet.UserId == user.Id && diet.IsActive, HttpContext.RequestAborted),
            workoutsImported = user.WorkoutsImported,
            authenticated = true,
            googleLinked = google is not null && (await users.GetLoginsAsync(user)).Any(login => login.LoginProvider == GoogleDefaults.AuthenticationScheme),
            roles = await users.GetRolesAsync(user),
            csrfToken = antiforgery.GetAndStoreTokens(HttpContext).RequestToken
        });
    }

    [AllowAnonymous, HttpGet("login")]
    [EnableRateLimiting(RequestLimits.Authentication)]
    public IActionResult ExternalLogin([FromQuery] string? returnUrl)
    {
        if (provider is null) return NotFound();
        var destination = Url.IsLocalUrl(returnUrl) ? returnUrl! : DefaultSignedInPath;
        if (User.Identity?.IsAuthenticated == true) return LocalRedirect(destination);
        return Challenge(new AuthenticationProperties { RedirectUri = destination }, OpenIdConnectDefaults.AuthenticationScheme);
    }

    [AllowAnonymous, HttpGet("google/login")]
    [EnableRateLimiting(RequestLimits.Authentication)]
    public IActionResult GoogleLogin([FromQuery] string? returnUrl)
    {
        if (google is null) return NotFound();
        var destination = Url.IsLocalUrl(returnUrl) ? Url.Content(returnUrl)! : DefaultSignedInPath;
        if (User.Identity?.IsAuthenticated == true) return GoogleRedirect(destination);
        return GoogleChallenge(destination);
    }

    [HttpPost("google/link")]
    public async Task<IActionResult> GoogleLink()
    {
        if (google is null) return NotFound();
        var user = await signIn.ValidateSecurityStampAsync(User);
        if (user is null) return Unauthorized(new { message = "Entre novamente para vincular sua conta Google." });
        return GoogleChallenge("/perfil", await users.GetUserIdAsync(user));
    }

    [AllowAnonymous, HttpGet("google/callback")]
    public async Task<IActionResult> GoogleCallback([FromQuery] string? flow, CancellationToken ct)
    {
        if (google is null) return NotFound();
        var info = await signIn.GetExternalLoginInfoAsync();
        if (info?.AuthenticationProperties is not { } properties ||
            info.LoginProvider != GoogleDefaults.AuthenticationScheme || string.IsNullOrWhiteSpace(info.ProviderKey) ||
            string.IsNullOrEmpty(flow) || properties.GetString(FitnessGoogleAuthentication.Flow) != flow)
            return GoogleError("falha");

        var linking = properties.GetString(FitnessGoogleAuthentication.Linking) == "true";
        var current = linking ? await signIn.ValidateSecurityStampAsync(User) : null;
        var validLink = current is not null &&
            await signIn.GetExternalLoginInfoAsync(await users.GetUserIdAsync(current)) is not null;
        await HttpContext.SignOutAsync(IdentityConstants.ExternalScheme);
        if (linking && !validLink) return GoogleError("falha");

        var email = info.Principal.FindFirstValue(ClaimTypes.Email)?.Trim().ToLowerInvariant();
        if (string.IsNullOrEmpty(email) || email.Length > 200 || !new EmailAddressAttribute().IsValid(email) ||
            !bool.TryParse(info.Principal.FindFirstValue(FitnessGoogleAuthentication.VerifiedEmail), out var verified) || !verified)
            return GoogleError("email-nao-verificado", linking);
        if (!pilot.AllowsGoogleSignIn(email, info.Principal.FindFirstValue(FitnessGoogleAuthentication.HostedDomain)))
            return GoogleError("convite", linking);

        var avatarUrl = ReadGoogleAvatar(info.Principal.FindFirstValue(FitnessGoogleAuthentication.Picture));

        var existing = await users.FindByLoginAsync(info.LoginProvider, info.ProviderKey);
        if (pilot.Enabled && existing is not null && users.NormalizeEmail(existing.Email) != users.NormalizeEmail(email))
            return GoogleError("convite", linking);

        if (current is not null)
        {
            if (users.NormalizeEmail(current.Email) != users.NormalizeEmail(email))
                return GoogleError("email-diferente", linking: true);

            var linked = existing is not null
                ? existing.Id == current.Id
                : await googleAccounts.LinkAsync(current, info, avatarUrl);
            return linked ? GoogleRedirect("/perfil?google=vinculado") : GoogleError("vinculo", linking: true);
        }

        if (User.Identity?.IsAuthenticated == true) return GoogleError("falha");
        if (existing is null)
        {
            if (await googleAccounts.EmailExistsAsync(email, ct)) return GoogleError("conta-existente");
            var name = info.Principal.FindFirstValue(ClaimTypes.Name)?.Trim();
            if (string.IsNullOrEmpty(name)) name = email.Split('@')[0];
            var length = Math.Min(name.Length, 120);
            if (char.IsHighSurrogate(name[length - 1])) length--;
            if (!await googleAccounts.CreateAsync(info, email, name[..length], avatarUrl, ct))
            {
                existing = await users.FindByLoginAsync(info.LoginProvider, info.ProviderKey);
                if (existing is null)
                    return GoogleError(await googleAccounts.EmailExistsAsync(email, ct) ? "conta-existente" : "falha");
                if (pilot.Enabled && users.NormalizeEmail(existing.Email) != users.NormalizeEmail(email))
                    return GoogleError("convite");
            }
        }

        var result = await signIn.ExternalLoginSignInAsync(info.LoginProvider, info.ProviderKey, isPersistent: false, bypassTwoFactor: false);
        if (!result.Succeeded)
        {
            if (result.RequiresTwoFactor) await HttpContext.SignOutAsync(IdentityConstants.TwoFactorUserIdScheme);
            return GoogleError("falha");
        }

        var destination = properties.GetString(FitnessGoogleAuthentication.Destination);
        return GoogleRedirect(Url.IsLocalUrl(destination) ? Url.Content(destination)! : DefaultSignedInPath);
    }

    private IActionResult GoogleChallenge(string destination, string? userId = null)
    {
        var flow = Guid.NewGuid().ToString("N");
        var callback = QueryHelpers.AddQueryString(Url.Action(nameof(GoogleCallback))!, "flow", flow);
        var properties = signIn.ConfigureExternalAuthenticationProperties(GoogleDefaults.AuthenticationScheme, callback, userId);
        properties.SetString(FitnessGoogleAuthentication.Flow, flow);
        properties.SetString(FitnessGoogleAuthentication.Destination, destination);
        if (userId is not null) properties.SetString(FitnessGoogleAuthentication.Linking, "true");
        return Challenge(properties, GoogleDefaults.AuthenticationScheme);
    }

    private IActionResult GoogleError(string code, bool linking = false) =>
        GoogleRedirect((linking ? "/perfil" : "/login") + "?google=" + code);

    private IActionResult GoogleRedirect(string path)
    {
        var origin = google!.FrontendOrigin;
        return origin.Length == 0 ? LocalRedirect(path) : Redirect(origin + path);
    }

    private static string? ReadGoogleAvatar(string? value)
    {
        if (value is null || value.Length > 2048 || !Uri.TryCreate(value, UriKind.Absolute, out var uri) ||
            uri.Scheme != Uri.UriSchemeHttps || !uri.IsDefaultPort || uri.UserInfo.Length != 0)
            return null;

        return uri.Host.EndsWith(".googleusercontent.com", StringComparison.OrdinalIgnoreCase) ||
            uri.Host.EndsWith(".ggpht.com", StringComparison.OrdinalIgnoreCase) ? uri.AbsoluteUri : null;
    }

    private BadRequestObjectResult AdultConfirmationRequired() =>
        BadRequest(new { message = "Confirme que você tem 18 anos ou mais para continuar.", code = "adult_confirmation_required" });


    private ObjectResult PilotSignInRequired() =>
        StatusCode(StatusCodes.Status403Forbidden, new { message = "Entre com a conta Google que recebeu o convite." });
}

public sealed record RegisterRequest(
    [Required(ErrorMessage = "Informe seu e-mail."), EmailAddress(ErrorMessage = "Informe um e-mail válido."),
        StringLength(200, ErrorMessage = "O e-mail deve ter até 200 caracteres.")] string Email);

public sealed record CompleteRegistrationRequest(
    [Required, StringLength(2048)] string Token,
    [Required(ErrorMessage = "Informe seu nome."), StringLength(120, ErrorMessage = "O nome deve ter até 120 caracteres.")] string Name,
    [Required(ErrorMessage = "Informe sua senha."), StringLength(128, ErrorMessage = "A senha deve ter até 128 caracteres.")] string Password,
    bool AdultConfirmed);

public sealed record ConfirmAdultRequest(bool AdultConfirmed);

public sealed record LoginRequest(
    [Required(ErrorMessage = "Informe seu e-mail."), EmailAddress(ErrorMessage = "Informe um e-mail válido."),
        StringLength(200, ErrorMessage = "O e-mail deve ter até 200 caracteres.")] string Email,
    [Required(ErrorMessage = "Informe sua senha."), StringLength(128, ErrorMessage = "A senha deve ter até 128 caracteres.")] string Password);
