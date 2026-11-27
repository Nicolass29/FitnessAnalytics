namespace FitnessAnalytics.Server.Services;

public interface ICurrentUserService
{
    // Id do usuário que está fazendo a requisição
    Task<int> GetUserIdAsync(CancellationToken ct);
}