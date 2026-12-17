using FitnessAnalytics.Server.Dtos.MealLogs;
using FitnessAnalytics.Server.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using System.ComponentModel.DataAnnotations;
namespace FitnessAnalytics.Server.Controllers;

[ApiController]
[Authorize]
[Route("api")]
public class MealLogsController : ControllerBase
{
    private readonly IMealLogService _mealLogService;

    public MealLogsController(IMealLogService mealLogService)
    {
        _mealLogService = mealLogService;
    }

    // POST api/meals/5/complete
    [HttpPost("meals/{mealId:int}/complete")]
    [ProducesResponseType(typeof(MealCompletionResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<MealCompletionResponse>> Complete(int mealId, CancellationToken ct)
    {
        var result = await _mealLogService.CompleteAsync(mealId, ct);
        return Ok(result);
    }

    // DELETE api/meals/5/complete
    [HttpDelete("meals/{mealId:int}/complete")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Undo(int mealId, CancellationToken ct)
    {
        await _mealLogService.UndoAsync(mealId, ct);
        return NoContent();
    }
    // GET api/meal-logs/adherence?days=7
    [HttpGet("meal-logs/adherence")]
    [ProducesResponseType(typeof(MealAdherenceResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public async Task<ActionResult<MealAdherenceResponse>> GetAdherence(
        [FromQuery, Range(1, 90, ErrorMessage = "O período deve estar entre 1 e 90 dias.")] int days = 7,
        CancellationToken ct = default,
        [FromQuery] bool currentWeek = false)
    {
        var adherence = await _mealLogService.GetAdherenceAsync(days, ct, currentWeek);
        return Ok(adherence);
    }
}
