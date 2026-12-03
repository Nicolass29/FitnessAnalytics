using FitnessAnalytics.Server.Dtos.WorkoutSessions;
using FitnessAnalytics.Server.Dtos.WorkoutSessions.Adherence;
using FitnessAnalytics.Server.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;


namespace FitnessAnalytics.Server.Controllers;

[ApiController]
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
    public async Task<ActionResult<WorkoutSessionResponse>> Create(
        [FromBody] WorkoutSessionRequest request,
        CancellationToken ct)
    {
        var result = await _service.CreateAsync(request, ct);

        return StatusCode(StatusCodes.Status201Created, result);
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
        var result = await _service.GetAdherenceAsync(
            startDate,
            endDate,
            ct);

        return Ok(result);
    }

}