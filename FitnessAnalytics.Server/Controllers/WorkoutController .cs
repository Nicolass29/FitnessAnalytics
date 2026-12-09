
using FitnessAnalytics.Server.Dtos.Workouts;
using FitnessAnalytics.Server.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace FitnessAnalytics.Server.Controllers;

[ApiController]
[Authorize]
[Route("api/workouts")]
public class WorkoutController : ControllerBase
{
    private readonly IWorkoutService _workoutService;

    public WorkoutController(IWorkoutService workoutService)
    {
        _workoutService = workoutService;
    }

    /// <summary>
    /// Retorna todos os treinos ativos do usuário autenticado.
    /// </summary>
    [HttpGet("bringAll")]
    [ProducesResponseType(typeof(IReadOnlyList<WorkoutResponse>), StatusCodes.Status200OK)]
    public async Task<ActionResult<IReadOnlyList<WorkoutResponse>>> GetAll(
        CancellationToken ct)
    {
        var workouts = await _workoutService.GetAllAsync(ct);

        return Ok(workouts);
    }
}
