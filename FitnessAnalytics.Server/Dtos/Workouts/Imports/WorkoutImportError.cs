namespace FitnessAnalytics.Server.Dtos.Workouts.Import;

public class WorkoutImportError
{
    public string Sheet { get; set; } = string.Empty;

    public int Row { get; set; }

    public string Column { get; set; } = string.Empty;

    public string Message { get; set; } = string.Empty;
}