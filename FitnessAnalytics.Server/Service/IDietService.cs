
using FitnessAnalytics.Server.Dtos.Diet;
using FitnessAnalytics.Server.Dtos.DietImport;
namespace FitnessAnalytics.Server.Service;

public interface IDietService
{
    // Histórico do usuário atual, da mais recente para a mais antiga
    Task<DietResponse> GetCurrentAsync(CancellationToken ct);
    // Lança NotFoundException se não existir (ou se for de outro usuário)
    //Task<DietResponse> GetByIdAsync(int id, CancellationToken ct);

    //// Lança ConflictException se já houver avaliação nesta data
    //Task<DietResponse> CreateAsync(SaveDietRequest request, CancellationToken ct);

    //// Lança NotFoundException ou ConflictException
    //Task<DietResponse> UpdateAsync(int id, SaveDietRequest request, CancellationToken ct);

    //// Lança NotFoundException
    //Task DeleteAsync(int id, CancellationToken ct);

    Task<DietResponse> ImportAsync(
        DietImportPreviewResponse preview,
        CancellationToken ct);
}
