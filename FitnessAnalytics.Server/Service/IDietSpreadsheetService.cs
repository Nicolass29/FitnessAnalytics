using FitnessAnalytics.Server.Dtos.Diet;
using FitnessAnalytics.Server.Dtos.DietImport;

namespace FitnessAnalytics.Server.Services;

public interface IDietSpreadsheetService
{
    // Planilha modelo (.xlsx) com instruções e um exemplo preenchido
    byte[] BuildTemplate();

    // Exporta a dieta atual preenchida com dados reais.
    byte[] ExportDiet(DietResponse diet);

    // Importa uma planilha de dieta e retorna uma pré-visualização do que será importado.
    DietImportPreviewResponse PreviewImport(Stream file, CancellationToken ct = default);
}