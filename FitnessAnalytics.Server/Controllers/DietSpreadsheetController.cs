
using FitnessAnalytics.Server.Dtos.Diet;
using FitnessAnalytics.Server.Dtos.DietImport;
using FitnessAnalytics.Server.Service;
using FitnessAnalytics.Server.Services;
using FitnessAnalytics.Server.Middleware;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;

namespace FitnessAnalytics.Server.Controllers;

[ApiController]
[Authorize]
[Route("api/[controller]")]
public class DietSpreadsheetController : ControllerBase
{
    private readonly IDietSpreadsheetService _spreadsheetService;
    private readonly IDietService _dietService;

    public DietSpreadsheetController(
     IDietSpreadsheetService spreadsheetService,
     IDietService dietService)
    {
        _spreadsheetService = spreadsheetService;
        _dietService = dietService;
    }

    // GET: api/DietSpreadsheet/template
    [HttpGet("template")]
    public IActionResult DownloadTemplate()
    {
        var file = _spreadsheetService.BuildTemplate();

        return File(
            file,
            "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet",
            "ModeloDieta.xlsx"
        );
    }
    [HttpPost("import/preview")]
    [EnableRateLimiting(RequestLimits.Imports)]
    [RequireCompleteProfile]
    [Consumes("multipart/form-data")]
    public ActionResult<DietImportPreviewResponse> PreviewImport(
        IFormFile file)
    {
        if (file == null || file.Length == 0)
        {
            return BadRequest(new
            {
                message = "Envie um arquivo Excel válido."
            });
        }

        if (!Path.GetExtension(file.FileName)
                .Equals(".xlsx", StringComparison.OrdinalIgnoreCase))
        {
            return BadRequest(new
            {
                message = "O arquivo precisa estar no formato .xlsx."
            });
        }

        if (file.Length > 5 * 1024 * 1024)
        {
            return BadRequest(new
            {
                message = "O arquivo não pode ultrapassar 5 MB."
            });
        }

        try
        {
            using var stream = file.OpenReadStream();

            var preview = _spreadsheetService.PreviewImport(stream);

            return Ok(preview);
        }
        catch (Exception ex) when (
            ex is not OperationCanceledException)
        {
            return BadRequest(new
            {
                message = "Não foi possível ler a planilha. Verifique se o arquivo é um Excel válido e se segue o modelo disponibilizado."
            });
        }
    }

    [HttpPost]
    [EnableRateLimiting(RequestLimits.Imports)]
    [RequireCompleteProfile]
    [Consumes("multipart/form-data")]
    public async Task<ActionResult<DietResponse>> Import(
        IFormFile file,
        CancellationToken ct)
    {
        if (file == null || file.Length == 0)
        {
            return BadRequest(new
            {
                message = "Envie um arquivo Excel válido."
            });
        }

        if (!Path.GetExtension(file.FileName)
            .Equals(".xlsx", StringComparison.OrdinalIgnoreCase))
        {
            return BadRequest(new
            {
                message = "O arquivo precisa estar no formato .xlsx."
            });
        }

        if (file.Length > 5 * 1024 * 1024)
        {
            return BadRequest(new
            {
                message = "O arquivo não pode ultrapassar 5 MB."
            });
        }

        try
        {
            using var stream = file.OpenReadStream();

            // Lê e valida novamente o Excel.
            var preview = _spreadsheetService.PreviewImport(stream);

            // Impede a gravação se houver erros.
            if (!preview.IsValid || preview.Errors.Count > 0)
            {
                return BadRequest(preview);
            }

            // Cria a nova dieta e arquiva a anterior.
            var diet = await _dietService.ImportAsync(preview, ct);

            return Created("/api/diet/current", diet);
        }
        catch (ArgumentException ex)
        {
            return BadRequest(new
            {
                message = ex.Message
            });
        }
        catch (ClosedXML.Excel.Exceptions.ClosedXMLException)
        {
            return BadRequest(new
            {
                message = "Não foi possível ler o arquivo Excel."
            });
        }
    }

}
