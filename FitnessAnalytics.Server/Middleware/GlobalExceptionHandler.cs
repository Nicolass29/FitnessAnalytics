using FitnessAnalytics.Server.Exceptions;
using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.Mvc;
using Npgsql;

namespace FitnessAnalytics.Server.Middleware;

// Converte exceções em respostas ProblemDetails (padrão RFC 7807)
public class GlobalExceptionHandler : IExceptionHandler
{
    private readonly ILogger<GlobalExceptionHandler> _logger;

    private readonly IHostEnvironment _environment;

    public GlobalExceptionHandler(ILogger<GlobalExceptionHandler> logger, IHostEnvironment environment)
    {
        _logger = logger;
        _environment = environment;
    }

    public async ValueTask<bool> TryHandleAsync(
        HttpContext httpContext,
        Exception exception,
        CancellationToken cancellationToken)
    {
        var (status, title) = exception switch
        {
            NotFoundException => (StatusCodes.Status404NotFound, "Não encontrado"),
            BodyConsentRequiredException => (StatusCodes.Status403Forbidden, "Consentimento necessário"),
            ConflictException => (StatusCodes.Status409Conflict, "Conflito"),
            _ => (StatusCodes.Status500InternalServerError, "Erro interno do servidor")
        };

        if (status == StatusCodes.Status500InternalServerError)
        {
            if (_environment.IsDevelopment())
            {
                _logger.LogError(exception, "Erro não tratado");
            }
            else
            {
                var cause = exception.GetBaseException();
                _logger.LogError("Falha inesperada {ExceptionType}. SQLSTATE {SqlState}. Rastreio {TraceId}.",
                    cause.GetType().Name, (cause as PostgresException)?.SqlState, httpContext.TraceIdentifier);
            }
        }

        var problem = new ProblemDetails
        {
            Status = status,
            Title = title,
            // Em erros 500 não expomos detalhes internos
            Detail = status == StatusCodes.Status500InternalServerError
                ? null
                : exception.Message
        };

        httpContext.Response.StatusCode = status;
        await httpContext.Response.WriteAsJsonAsync(problem, cancellationToken);

        return true;
    }
}
