
using FitnessAnalytics.Server.Service;
using FitnessAnalytics.Server.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace FitnessAnalytics.Server.Controllers;

[ApiController]
[Authorize]
[Route("api/workouts/export")]
public class WorkoutSpreadsheetController : ControllerBase
{
    private readonly IWorkoutSpreadsheetService _spreadsheetService;

    public WorkoutSpreadsheetController(
        IWorkoutSpreadsheetService spreadsheetService)
    {
        _spreadsheetService = spreadsheetService;
    }

    [HttpGet("template")]
    [ProducesResponseType(
        StatusCodes.Status200OK,
        Type = typeof(FileContentResult))]
    public IActionResult ExportTemplate()
    {
        var file = _spreadsheetService.BuildTemplate();

        return File(
            file,
            "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet",
            "Modelo_Importacao_Treinos.xlsx");
    }
}
