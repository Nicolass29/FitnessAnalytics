namespace FitnessAnalytics.Server.Exceptions;

public sealed class BodyConsentRequiredException() : Exception(FitnessAnalytics.Server.Services.BodyConsent.RequiredMessage);

// Recurso não existe (vira HTTP 404)
public class NotFoundException : Exception
{
    public NotFoundException(string message) : base(message)
    {
    }
}

// Conflito com o estado atual, ex.: registro duplicado (vira HTTP 409)
public class ConflictException : Exception
{
    public ConflictException(string message) : base(message)
    {
    }
}
