namespace FitnessAnalytics.Server.Dtos.DietImport;

public class DietImportError
{
    public int Row { get; set; }

    public string Column { get; set; } = string.Empty;

    public string Message { get; set; } = string.Empty;
}