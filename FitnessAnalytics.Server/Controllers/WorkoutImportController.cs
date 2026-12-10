
using FitnessAnalytics.Server.Dtos.Workouts.Import;
using FitnessAnalytics.Server.Services;
using FitnessAnalytics.Server.Middleware;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.EntityFrameworkCore;
namespace FitnessAnalytics.Server.Controllers;

[ApiController]
[Authorize]
[Route("api/workouts/import")]
[EnableRateLimiting(RequestLimits.Imports)]
public class WorkoutImportController : ControllerBase
{
    private readonly IWorkoutImportService _service;

    public WorkoutImportController(IWorkoutImportService service)
    {
        _service = service;
    }

    [HttpPost("preview")]
    [RequireCompleteProfile]
    [Consumes("multipart/form-data")]
    public async Task<ActionResult<WorkoutImportPreviewResponse>> Preview(
        IFormFile file,
        CancellationToken ct)
    {
        var validation = ValidateFile(file);

        if (validation != null)
            return BadRequest(validation);

        try
        {
            await using var stream = file.OpenReadStream();

            var result = await _service.PreviewAsync(stream, ct);

            return Ok(result);
        }
        catch (InvalidDataException ex)
        {
            return BadRequest(ex.Message);
        }
        catch (ArgumentException)
        {
            return BadRequest(
                "Não foi possível interpretar o arquivo. Verifique se ele é um Excel válido.");
        }
        catch (FormatException)
        {
            return BadRequest("O arquivo possui um formato de dados inválido.");
        }
    }

    [HttpPost]
    [RequireCompleteProfile]
    [Consumes("multipart/form-data")]
    public async Task<ActionResult<WorkoutImportResultResponse>> Import(
        IFormFile file,
        CancellationToken ct)
    {
        var validation = ValidateFile(file);

        if (validation != null)
            return BadRequest(validation);

        try
        {
            await using var stream = file.OpenReadStream();

            var result = await _service.ImportAsync(stream, ct);

            if (!result.IsValid)
                return BadRequest(result);

            return Ok(result);
        }
        catch (InvalidDataException ex)
        {
            return BadRequest(ex.Message);
        }
        catch (ArgumentException)
        {
            return BadRequest(
                "Não foi possível interpretar o arquivo. Verifique se ele é um Excel válido.");
        }
        catch (FormatException)
        {
            return BadRequest("O arquivo possui um formato de dados inválido.");
        }
        catch (DbUpdateException ex)
        {
            Console.WriteLine("ERRO AO SALVAR IMPORTAÇÃO:");
            Console.WriteLine(ex.ToString());

            if (ex.InnerException is Npgsql.PostgresException pgEx)
            {
                Console.WriteLine($"Código PostgreSQL: {pgEx.SqlState}");
                Console.WriteLine($"Restrição: {pgEx.ConstraintName}");
                Console.WriteLine($"Detalhes: {pgEx.MessageText}");
            }

            return Conflict(
                "Não foi possível salvar a importação. Verifique os dados e tente novamente."
            );
        }
    }

    private static string? ValidateFile(IFormFile file)
    {
        if (file == null || file.Length == 0)
            return "Envie um arquivo Excel válido.";

        if (!Path.GetExtension(file.FileName)
                .Equals(".xlsx", StringComparison.OrdinalIgnoreCase))
        {
            return "O arquivo precisa estar no formato .xlsx.";
        }

        const long maxFileSize = 10 * 1024 * 1024;

        if (file.Length > maxFileSize)
            return "O arquivo não pode ultrapassar 10 MB.";

        return null;
    }
}
