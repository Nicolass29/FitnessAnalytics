namespace FitnessAnalytics.Server.Dtos.DietImport;

public class DietImportMealPreview
{
    public string Name { get; set; } = string.Empty;

    public string Time { get; set; } = string.Empty;

    public List<string> Foods { get; set; } = new();
}