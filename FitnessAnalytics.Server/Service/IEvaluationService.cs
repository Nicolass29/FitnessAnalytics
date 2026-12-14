using FitnessAnalytics.Server.Dtos.Evaluations;

namespace FitnessAnalytics.Server.Services;

public interface IEvaluationService
{
    // Histórico do usuário atual, da mais recente para a mais antiga
    Task<IReadOnlyList<EvaluationResponse>> GetAllAsync(CancellationToken ct, int? limit = null);

    // Lança NotFoundException se não existir (ou se for de outro usuário)
    Task<EvaluationResponse> GetByIdAsync(int id, CancellationToken ct);

    // Lança ConflictException se já houver avaliação nesta data
    Task<EvaluationResponse> CreateAsync(SaveEvaluationRequest request, CancellationToken ct);

    Task<int> ImportAsync(IReadOnlyList<EvaluationImportItem> items, CancellationToken ct);

    // Lança NotFoundException ou ConflictException
    Task<EvaluationResponse> UpdateAsync(int id, SaveEvaluationRequest request, CancellationToken ct);

    // Lança NotFoundException
    Task DeleteAsync(int id, CancellationToken ct);
    // Valores atuais e variação em relação ao mês anterior (para os cards)
    Task<EvaluationSummaryResponse> GetSummaryAsync(CancellationToken ct);
    // Séries de peso, gordura, músculo e cintura dos últimos N meses (para os gráficos)
    Task<EvaluationEvolutionResponse> GetEvolutionAsync(int months, CancellationToken ct);
}
