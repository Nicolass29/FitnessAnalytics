using FitnessAnalytics.Server.Dtos.WorkoutSessions;
using FitnessAnalytics.Server.Dtos.WorkoutSessions.Adherence;
using FitnessAnalytics.Server.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;


namespace FitnessAnalytics.Server.Controllers;

[ApiController]
[Authorize]
[Route("api/workout-sessions")]
public class WorkoutSessionController : ControllerBase
{
    private readonly IWorkoutSessionService _service;

    public WorkoutSessionController(IWorkoutSessionService service)
    {
        _service = service;
    }

    [HttpPost]
    [ProducesResponseType(
        typeof(WorkoutSessionResponse),
        StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<ActionResult<WorkoutSessionResponse>> Create(
        [FromBody] WorkoutSessionRequest request,
        CancellationToken ct)
    {
        try
        {
            var result = await _service.CreateAsync(request, ct);
            return StatusCode(StatusCodes.Status201Created, result);
        }
        catch (ArgumentException ex)
        {
            return BadRequest(ex.Message);
        }
    }

    [HttpGet("schedule")]
    public async Task<ActionResult<WorkoutScheduleResponse>> GetSchedule(CancellationToken ct)
    {
        return Ok(await _service.GetScheduleAsync(ct));
    }

    [HttpGet("adherence")]
    [ProducesResponseType(
        typeof(WorkoutAdherenceResponse),
        StatusCodes.Status200OK)]
    public async Task<ActionResult<WorkoutAdherenceResponse>> GetAdherence(
        [FromQuery] DateOnly startDate,
        [FromQuery] DateOnly endDate,
        CancellationToken ct)
    {
        if (startDate == default || endDate == default || startDate > endDate)
            return BadRequest("Informe um período válido para consultar a adesão.");

        var result = await _service.GetAdherenceAsync(startDate, endDate, ct);
        return Ok(result);
    }

}
