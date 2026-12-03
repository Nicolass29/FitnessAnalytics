using FitnessAnalytics.Server.Dtos.MealLogs;

namespace FitnessAnalytics.Server.Services;

public interface IMealLogService
{
    // Marca a refeição como concluída hoje. Se já estava marcada, devolve o registro existente.
    // Lança NotFoundException se a refeição não for da dieta ativa do usuário.
    Task<MealCompletionResponse> CompleteAsync(int mealId, CancellationToken ct);

    // Desfaz a conclusão de hoje. Não dá erro se não estava marcada.
    // Lança NotFoundException se a refeição não for da dieta ativa do usuário.
    Task UndoAsync(int mealId, CancellationToken ct);
    // Planejado x concluído por dia nos últimos N dias (para o gráfico de adesão).
    // Lança NotFoundException se o usuário não tiver dieta ativa.
    Task<MealAdherenceResponse> GetAdherenceAsync(int days, CancellationToken ct);
}