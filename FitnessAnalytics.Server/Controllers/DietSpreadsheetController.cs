using FitnessAnalytics.Server.Dtos.Diet;
using FitnessAnalytics.Server.Dtos.DietImport;
using FitnessAnalytics.Server.Middleware;
using FitnessAnalytics.Server.Models;
using FitnessAnalytics.Server.Service;
using FitnessAnalytics.Server.Services;
using FitnessAnalytics.Server.Spreadsheets;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Http.Timeouts;
using Microsoft.AspNetCore.RateLimiting;

namespace FitnessAnalytics.Server.Controllers;

[ApiController]
[Authorize]
[Route("api/[controller]")]
public class DietSpreadsheetController : ControllerBase
{
    private readonly IDietSpreadsheetService _spreadsheetService;
    private readonly IDietService _dietService;

    public DietSpreadsheetController(IDietSpreadsheetService spreadsheetService, IDietService dietService)
    {
        _spreadsheetService = spreadsheetService;
        _dietService = dietService;
    }

    [HttpGet("template")]
    public IActionResult DownloadTemplate() => File(
        _spreadsheetService.BuildTemplate(),
        "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet",
        "ModeloDieta.xlsx");

    [HttpPost("import/preview")]
    [HttpPost("/api/professional/{linkId:guid}/diet/import/preview")]
    [DelegatedImport(ProfessionalScope.Diet)]
    [EnableRateLimiting(RequestLimits.Imports)]
    [RequestTimeout(RequestLimits.Imports)]
    [Consumes("multipart/form-data")]
    [RequestSizeLimit(6 * 1024 * 1024)]
    public ActionResult<DietImportPreviewResponse> PreviewImport(IFormFile file, CancellationToken ct)
    {
        var validation = ValidateFile(file);
        if (validation is not null)
            return BadRequest(new { message = validation });

        try
        {
            using var stream = PdfImport.Open(file, ImportDocument.Diet, ct);
            return Ok(_spreadsheetService.PreviewImport(stream, ct));
        }
        catch (InvalidDataException ex)
        {
            return BadRequest(new { message = ex.Message });
        }
        catch (Exception ex) when (ex is not (OperationCanceledException or OutOfMemoryException))
        {
            return BadRequest(new { message = "Não foi possível ler o arquivo. Verifique se ele segue o modelo de dieta." });
        }
    }

    [HttpPost]
    [HttpPost("/api/professional/{linkId:guid}/diet/import")]
    [DelegatedImport(ProfessionalScope.Diet, write: true)]
    [EnableRateLimiting(RequestLimits.Imports)]
    [RequestTimeout(RequestLimits.Imports)]
    [Consumes("multipart/form-data")]
    [RequestSizeLimit(6 * 1024 * 1024)]
    public async Task<ActionResult<DietResponse>> Import(IFormFile file, CancellationToken ct)
    {
        var validation = ValidateFile(file);
        if (validation is not null)
            return BadRequest(new { message = validation });

        try
        {
            using var stream = PdfImport.Open(file, ImportDocument.Diet, ct);
            var preview = _spreadsheetService.PreviewImport(stream, ct);
            if (!preview.IsValid || preview.Errors.Count > 0)
                return BadRequest(preview);

            var diet = await _dietService.ImportAsync(preview, ct);
            return Created("/api/diet/current", diet);
        }
        catch (InvalidDataException ex)
        {
            return BadRequest(new { message = ex.Message });
        }
        catch (ArgumentException ex)
        {
            return BadRequest(new { message = ex.Message });
        }
        catch (ClosedXML.Excel.Exceptions.ClosedXMLException)
        {
            return BadRequest(new { message = "Não foi possível ler o arquivo. Verifique se ele segue o modelo de dieta." });
        }
    }

    private static string? ValidateFile(IFormFile? file)
    {
        if (file is null || file.Length == 0)
            return "Envie um arquivo Excel (.xlsx) ou PDF com conteúdo.";
        if (!PdfImport.IsSupported(file.FileName))
            return "O arquivo precisa estar no formato .xlsx ou .pdf.";
        if (file.Length > 5 * 1024 * 1024)
            return "O arquivo não pode ultrapassar 5 MB.";

        return null;
    }
}
