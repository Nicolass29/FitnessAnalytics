using FitnessAnalytics.Server.Dtos.Evaluations;
using FitnessAnalytics.Server.Services;
using Microsoft.AspNetCore.Mvc;
using System.ComponentModel.DataAnnotations;
namespace FitnessAnalytics.Server.Controllers;

[ApiController]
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
    public async Task<ActionResult<IReadOnlyList<EvaluationResponse>>> GetAll(CancellationToken ct)
    {
        var evaluations = await _evaluationService.GetAllAsync(ct);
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
}