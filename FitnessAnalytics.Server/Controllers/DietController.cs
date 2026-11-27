using FitnessAnalytics.Server.Dtos.Diet;
using FitnessAnalytics.Server.Service;
using FitnessAnalytics.Server.Services;
using Microsoft.AspNetCore.Mvc;

namespace FitnessAnalytics.Server.Controllers;
[ApiController]
[Route("api/diet")]
public class DietController : ControllerBase
{
    private readonly IDietService _dietService;
    public DietController(IDietService dietService)
    {
        _dietService = dietService;
    }
    [HttpGet("current")]
    public async Task<ActionResult<DietResponse>> GetCurrent(CancellationToken ct)
    {
        var diet = await _dietService.GetCurrentAsync(ct);
        return Ok(diet);
    }

}
