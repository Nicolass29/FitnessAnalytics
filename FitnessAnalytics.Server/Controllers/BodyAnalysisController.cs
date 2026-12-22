using FitnessAnalytics.Server.Dtos.BodyAnalysis;
using FitnessAnalytics.Server.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace FitnessAnalytics.Server.Controllers;

[ApiController]
[Authorize]
[TypeFilter(typeof(FitnessAnalytics.Server.Middleware.BodyConsentFilter))]
[Route("api/body-analysis")]
public class BodyAnalysisController : ControllerBase
{
    private readonly IBodyAnalysisService _bodyAnalysisService;

    public BodyAnalysisController(IBodyAnalysisService bodyAnalysisService)
    {
        _bodyAnalysisService = bodyAnalysisService;
    }

    // GET api/body-analysis
    [HttpGet]
    [ProducesResponseType(typeof(BodyAnalysisResponse), StatusCodes.Status200OK)]
    public async Task<ActionResult<BodyAnalysisResponse>> Get(CancellationToken ct)
    {
        var analysis = await _bodyAnalysisService.GetAsync(ct);
        return Ok(analysis);
    }
}
