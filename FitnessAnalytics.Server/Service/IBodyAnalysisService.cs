using FitnessAnalytics.Server.Dtos.BodyAnalysis;

namespace FitnessAnalytics.Server.Services;

public interface IBodyAnalysisService
{
    // Análise do usuário atual com base na avaliação mais recente e no perfil
    Task<BodyAnalysisResponse> GetAsync(CancellationToken ct);
}