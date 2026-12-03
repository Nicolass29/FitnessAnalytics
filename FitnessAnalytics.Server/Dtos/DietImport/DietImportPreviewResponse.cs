namespace FitnessAnalytics.Server.Dtos.DietImport;

public class DietImportPreviewResponse
{
    public bool IsValid { get; set; }

    public string Goal { get; set; } = string.Empty;

    public int DailyCalories { get; set; }

    public int? ProteinGoalG { get; set; }

    public List<DietImportMealPreview> Meals { get; set; } = new();

    public List<DietImportError> Errors { get; set; } = new();
}