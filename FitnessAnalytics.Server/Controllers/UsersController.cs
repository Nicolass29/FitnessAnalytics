using FitnessAnalytics.Server.Authentication;
using FitnessAnalytics.Server.Dtos.Users;
using FitnessAnalytics.Server.Services;
using FitnessAnalytics.Server.Service;
using FitnessAnalytics.Server.Models;
using FitnessAnalytics.Server.Middleware;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace FitnessAnalytics.Server.Controllers;

[ApiController]
[Authorize]
[Route("api/users")]
public class UsersController : ControllerBase
{
    private readonly IUserService _userService;
    private readonly ProfilePhotoService _photos;

    public UsersController(IUserService userService, ProfilePhotoService photos)
    {
        _userService = userService;
        _photos = photos;
    }

    [HttpPut("me/body-consent")]
    public async Task<IActionResult> SetBodyConsent(BodyConsentRequest request,
        [FromServices] FitnessAnalytics.Server.Data.ApiContext db,
        [FromServices] ICurrentUserService currentUser, CancellationToken ct)
    {
        if (request.Version != BodyConsent.Version || request.Granted is null)
            return BadRequest(new { message = "Recarregue a página para consultar a versão atual do consentimento." });
        var id = await currentUser.GetUserIdAsync(ct);
        await using var transaction = await BodyConsent.LockAsync(db, id, ct);
        if (await BodyConsent.IsActiveAsync(db, id, ct) != request.Granted.Value)
        {
            db.BodyConsentDecisions.Add(new BodyConsentDecision
            {
                UserId = id, Version = BodyConsent.Version, Granted = request.Granted.Value, RecordedAt = DateTime.UtcNow
            });
            await db.SaveChangesAsync(ct);
        }
        if (transaction != null) await transaction.CommitAsync(ct);
        return NoContent();
    }

    // GET api/users/me
    [HttpGet("me")]
    [ProducesResponseType(typeof(UserResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<UserResponse>> GetProfile(CancellationToken ct)
    {
        var profile = await _userService.GetProfileAsync(ct);
        return Ok(profile);
    }

    // PUT api/users/me
    [HttpPut("me")]
    [ProducesResponseType(typeof(UserResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<UserResponse>> UpdateProfile(
        [FromBody] UpdateProfileRequest request,
        CancellationToken ct)
    {
        var profile = await _userService.UpdateProfileAsync(request, ct);
        return Ok(profile);
    }
    [HttpGet("me/export")]
    [EnableRateLimiting(RequestLimits.AccountData)]
    public async Task<IActionResult> Export([FromServices] AccountDataService data, CancellationToken ct)
    {
        if (!await HasRecentLoginAsync())
            return RecentLoginRequired("Saia e entre novamente. Depois, volte a Configurações para baixar seus dados.");

        return File(await data.ExportAsync(ct), "application/zip", "ritmado-meus-dados.zip");
    }

    [HttpDelete("me")]
    [EnableRateLimiting(RequestLimits.AccountData)]
    public async Task<IActionResult> DeleteAccount([FromBody] DeleteAccountRequest request,
        [FromServices] AccountDataService data, [FromServices] SignInManager<User> signIn, CancellationToken ct)
    {
        if (!string.Equals(request.Confirmation, "EXCLUIR", StringComparison.Ordinal))
            return BadRequest(new { message = "Digite EXCLUIR para confirmar a exclusão da conta." });

        if (!await HasRecentLoginAsync())
            return RecentLoginRequired("Saia e entre novamente para confirmar sua identidade antes de excluir a conta.");

        await data.DeleteAsync(ct);
        await signIn.SignOutAsync();
        return NoContent();
    }

    private async Task<bool> HasRecentLoginAsync()
    {
        var session = await HttpContext.AuthenticateAsync(IdentityConstants.ApplicationScheme);
        var now = DateTimeOffset.UtcNow;
        return long.TryParse(session.Properties?.GetString(FitnessAuthentication.SignedInAt), out var issuedAt)
            && issuedAt >= now.AddMinutes(-10).ToUnixTimeSeconds()
            && issuedAt <= now.ToUnixTimeSeconds();
    }

    private ObjectResult RecentLoginRequired(string message) =>
        StatusCode(StatusCodes.Status403Forbidden, new { message, code = "recent_login_required" });

    [HttpGet("me/photo")]
    public async Task<IActionResult> GetPhoto(CancellationToken ct)
    {
        var photo = await _photos.GetAsync(ct);
        if (photo is null) return NotFound();
        return File(photo.Content, photo.ContentType);
    }

    [HttpPut("me/photo")]
    [Consumes("multipart/form-data")]
    [RequestSizeLimit(ProfilePhotoService.MaxRequestSize)]
    [RequestFormLimits(MultipartBodyLengthLimit = ProfilePhotoService.MaxUploadSize)]
    public async Task<IActionResult> UploadPhoto(IFormFile file, CancellationToken ct)
    {
        try
        {
            return Ok(new { avatarUrl = await _photos.SaveAsync(file, ct) });
        }
        catch (InvalidDataException error)
        {
            return BadRequest(new { message = error.Message });
        }
    }
}

public sealed record DeleteAccountRequest(string Confirmation);
public sealed record BodyConsentRequest(string Version, bool? Granted);
