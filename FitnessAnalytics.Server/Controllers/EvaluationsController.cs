using FitnessAnalytics.Server.Dtos.Evaluations;
using FitnessAnalytics.Server.Services;
using FitnessAnalytics.Server.Middleware;
using FitnessAnalytics.Server.Spreadsheets;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Http.Timeouts;
using Microsoft.AspNetCore.RateLimiting;
using System.ComponentModel.DataAnnotations;
namespace FitnessAnalytics.Server.Controllers;

[ApiController]
[Authorize]
[TypeFilter(typeof(BodyConsentFilter))]
[Route("api/evaluations")]
public class EvaluationsController : ControllerBase
{
    private readonly IEvaluationService _evaluationService;

    public EvaluationsController(IEvaluationService evaluationService)
    {
        _evaluationService = evaluationService;
    }

    // GET api/evaluations
    [HttpGet]
    [ProducesResponseType(typeof(IReadOnlyList<EvaluationResponse>), StatusCodes.Status200OK)]
    public async Task<ActionResult<IReadOnlyList<EvaluationResponse>>> GetAll(
        [FromQuery, Range(1, 100, ErrorMessage = "O limite deve estar entre 1 e 100.")] int? limit,
        CancellationToken ct)
    {
        var evaluations = await _evaluationService.GetAllAsync(ct, limit);
        return Ok(evaluations);
    }

    // GET api/evaluations/5
    [HttpGet("{id:int}")]
    [ProducesResponseType(typeof(EvaluationResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<EvaluationResponse>> GetById(int id, CancellationToken ct)
    {
        var evaluation = await _evaluationService.GetByIdAsync(id, ct);
        return Ok(evaluation);
    }

    // POST api/evaluations
    [HttpPost]
    [ProducesResponseType(typeof(EvaluationResponse), StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<ActionResult<EvaluationResponse>> Create(
        [FromBody] SaveEvaluationRequest request,
        CancellationToken ct)
    {
        var evaluation = await _evaluationService.CreateAsync(request, ct);
        return CreatedAtAction(nameof(GetById), new { id = evaluation.Id }, evaluation);
    }

    // PUT api/evaluations/5
    [HttpPut("{id:int}")]
    [ProducesResponseType(typeof(EvaluationResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<ActionResult<EvaluationResponse>> Update(
        int id,
        [FromBody] SaveEvaluationRequest request,
        CancellationToken ct)
    {
        var evaluation = await _evaluationService.UpdateAsync(id, request, ct);
        return Ok(evaluation);
    }

    // DELETE api/evaluations/5
    [HttpDelete("{id:int}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Delete(int id, CancellationToken ct)
    {
        await _evaluationService.DeleteAsync(id, ct);
        return NoContent();
    }

    // GET api/evaluations/summary  
    [HttpGet("summary")]
    [ProducesResponseType(typeof(EvaluationSummaryResponse), StatusCodes.Status200OK)]
    public async Task<ActionResult<EvaluationSummaryResponse>> GetSummary(CancellationToken ct)
    {
        var summary = await _evaluationService.GetSummaryAsync(ct);
        return Ok(summary);
    }
    // GET api/evaluations/evolution?months=6
    [HttpGet("evolution")]
    [ProducesResponseType(typeof(EvaluationEvolutionResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public async Task<ActionResult<EvaluationEvolutionResponse>> GetEvolution(
        [FromQuery, Range(1, 24, ErrorMessage = "O período deve estar entre 1 e 24 meses.")] int months = 6,
        CancellationToken ct = default)
    {
        var evolution = await _evaluationService.GetEvolutionAsync(months, ct);
        return Ok(evolution);
    }

    [HttpGet("import/template")]
    public IActionResult DownloadImportTemplate() => File(
        EvaluationSpreadsheet.BuildTemplate(),
        "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet",
        "Modelo_Avaliacoes.xlsx");

    [HttpPost("import/preview")]
    [EnableRateLimiting(RequestLimits.Imports)]
    [RequestTimeout(RequestLimits.Imports)]
    [Consumes("multipart/form-data")]
    [RequestSizeLimit(6 * 1024 * 1024)]
    public async Task<ActionResult<EvaluationImportPreview>> PreviewImport(IFormFile file, CancellationToken ct)
    {
        var preview = ReadImport(file, ct);
        if (preview.Items.Count > 0)
        {
            var history = await _evaluationService.GetAllAsync(ct);
            var dates = history.Where(evaluation => !evaluation.IsProfileWeightOnly)
                .Select(evaluation => evaluation.Date).ToHashSet();
            foreach (var item in preview.Items)
            {
                if (dates.Contains(item.Evaluation.Date!.Value))
                {
                    preview.Errors.Add(new(item.Row, "Já existe uma avaliação registrada nesta data."));
                }
            }
        }
        return Ok(preview);
    }

    [HttpPost("import")]
    [EnableRateLimiting(RequestLimits.Imports)]
    [RequestTimeout(RequestLimits.Imports)]
    [Consumes("multipart/form-data")]
    [RequestSizeLimit(6 * 1024 * 1024)]
    public async Task<ActionResult> Import(IFormFile file, CancellationToken ct)
    {
        var preview = ReadImport(file, ct);
        if (!preview.IsValid) return BadRequest(preview);

        var imported = await _evaluationService.ImportAsync(preview.Items, ct);
        return Created("/api/evaluations", new { imported });
    }

    private static EvaluationImportPreview ReadImport(IFormFile file, CancellationToken ct)
    {
        if (file.Length > 0 && file.Length <= 5 * 1024 * 1024
            && PdfImport.IsSupported(file.FileName))
        {
            try
            {
                using var stream = PdfImport.Open(file, ImportDocument.Evaluations, ct);
                return EvaluationSpreadsheet.Preview(stream, ct);
            }
            catch (InvalidDataException ex)
            {
                return SpreadsheetError(ex.Message);
            }
            catch (Exception ex) when (ex is not OperationCanceledException && ex is not OutOfMemoryException)
            {
                return SpreadsheetError("Não foi possível ler o arquivo. Verifique o formato e use o modelo de avaliações.");
            }
        }

        return SpreadsheetError("Envie um arquivo Excel (.xlsx) ou PDF de até 5 MB.");
    }

    private static EvaluationImportPreview SpreadsheetError(string message)
    {
        var result = new EvaluationImportPreview();
        result.Errors.Add(new(0, message));
        return result;
    }
}
