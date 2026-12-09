using System.ComponentModel.DataAnnotations;
using FitnessAnalytics.Server.Authentication;
using FitnessAnalytics.Server.Data;
using FitnessAnalytics.Server.Models;
using Microsoft.AspNetCore.Antiforgery;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.OpenIdConnect;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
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
    LoginProvider? provider = null) : ControllerBase
{
    [AllowAnonymous, HttpGet("csrf")]
    public IActionResult Csrf() => Ok(new { csrfToken = antiforgery.GetAndStoreTokens(HttpContext).RequestToken });

    [AllowAnonymous, HttpGet("providers")]
    public IActionResult Providers() => Ok(new { externalLoginAvailable = provider is not null });

    [AllowAnonymous, HttpPost("register")]
    public async Task<IActionResult> Register(RegisterRequest request, CancellationToken ct)
    {
        var email = request.Email.ToLowerInvariant();
        var normalizedEmail = users.NormalizeEmail(email);
        if (await db.Users.AnyAsync(u => u.NormalizedEmail == normalizedEmail || u.Email!.ToLower() == email, ct))
            return DuplicateEmail();

        var user = new User { Name = request.Name.Trim(), Email = email, UserName = Guid.NewGuid().ToString("N") };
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
            return DuplicateEmail();
        }

        if (result.Succeeded)
            return StatusCode(StatusCodes.Status201Created);

        if (result.Errors.Any(error => error.Code == nameof(IdentityErrorDescriber.DuplicateEmail)))
            return DuplicateEmail();

        return BadRequest(new { message = string.Join(" ", result.Errors.Select(error => error.Description)) });
    }

    [AllowAnonymous, HttpPost("login")]
    public async Task<IActionResult> Login(LoginRequest request)
    {
        var user = await users.FindByEmailAsync(request.Email.Trim());
        if (user?.PasswordHash is not null)
        {
            var result = await signIn.PasswordSignInAsync(user, request.Password, isPersistent: false, lockoutOnFailure: true);
            if (result.Succeeded) return NoContent();
        }

        return Unauthorized(new { message = "E-mail ou senha inválidos. Após várias tentativas, aguarde 15 minutos antes de tentar novamente." });
    }

    [HttpPost("logout")]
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

    [HttpGet("me")]
    public async Task<IActionResult> Me()
    {
        var user = await users.GetUserAsync(User);
        if (user is null) return Unauthorized(new { message = "Entre para continuar." });

        return Ok(new
        {
            id = user.Id,
            email = user.Email,
            nome = user.Name,
            roles = await users.GetRolesAsync(user),
            csrfToken = antiforgery.GetAndStoreTokens(HttpContext).RequestToken
        });
    }

    [AllowAnonymous, HttpGet("login")]
    public IActionResult ExternalLogin([FromQuery] string? returnUrl)
    {
        if (provider is null) return NotFound();
        var destination = Url.IsLocalUrl(returnUrl) ? returnUrl! : "/treinos";
        if (User.Identity?.IsAuthenticated == true) return LocalRedirect(destination);
        return Challenge(new AuthenticationProperties { RedirectUri = destination }, OpenIdConnectDefaults.AuthenticationScheme);
    }

    private ConflictObjectResult DuplicateEmail() => Conflict(new { message = "Já existe um perfil com este e-mail." });
}

public sealed record RegisterRequest(
    [Required(ErrorMessage = "Informe seu nome."), StringLength(120, ErrorMessage = "O nome deve ter até 120 caracteres.")] string Name,
    [Required(ErrorMessage = "Informe seu e-mail."), EmailAddress(ErrorMessage = "Informe um e-mail válido."),
        StringLength(200, ErrorMessage = "O e-mail deve ter até 200 caracteres.")] string Email,
    [Required(ErrorMessage = "Informe sua senha."), StringLength(128, ErrorMessage = "A senha deve ter até 128 caracteres.")] string Password);

public sealed record LoginRequest(
    [Required(ErrorMessage = "Informe seu e-mail."), EmailAddress(ErrorMessage = "Informe um e-mail válido."),
        StringLength(200, ErrorMessage = "O e-mail deve ter até 200 caracteres.")] string Email,
    [Required(ErrorMessage = "Informe sua senha."), StringLength(128, ErrorMessage = "A senha deve ter até 128 caracteres.")] string Password);
