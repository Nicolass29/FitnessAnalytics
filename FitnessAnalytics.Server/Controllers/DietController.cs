
using FitnessAnalytics.Server.Dtos.Diet;
using FitnessAnalytics.Server.Service;
using FitnessAnalytics.Server.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace FitnessAnalytics.Server.Controllers;

[ApiController]
[Authorize]
[Route("api/diet")]
public class DietController : ControllerBase
{
    private readonly IDietService _dietService;
    private readonly IDietSpreadsheetService _dietSpreadsheetService;

    public DietController(
        IDietService dietService,
        IDietSpreadsheetService dietSpreadsheetService)
    {
        _dietService = dietService;
        _dietSpreadsheetService = dietSpreadsheetService;
    }

    // GET: api/diet/current
    [HttpGet("current")]
    public async Task<ActionResult<DietResponse?>> GetCurrent(
        CancellationToken ct)
    {
        var diet = await _dietService.GetCurrentAsync(ct);

        return new JsonResult(diet);
    }

    // GET: api/diets/current/export
    [HttpGet("/api/diets/current/export")]
    public async Task<IActionResult> ExportCurrent(
        CancellationToken ct)
    {
        // Busca a dieta ativa do usuário atual.
        var diet = await _dietService.GetCurrentAsync(ct);
        if (diet is null) return new JsonResult(null);

        // Gera o Excel com os dados reais.
        var file = _dietSpreadsheetService.ExportDiet(diet);

        // Retorna o arquivo para download.
        return File(
            file,
            "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet",
            "MinhaDieta.xlsx"
        );
    }
}
