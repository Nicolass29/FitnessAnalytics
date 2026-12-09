using FitnessAnalytics.Server.Dtos.Users;
using FitnessAnalytics.Server.Services;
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
    [HttpGet("me/photo")]
    public async Task<IActionResult> GetPhoto(CancellationToken ct)
    {
        var photo = await _photos.GetAsync(ct);
        if (photo is null) return NotFound();
        Response.Headers["X-Content-Type-Options"] = "nosniff";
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
