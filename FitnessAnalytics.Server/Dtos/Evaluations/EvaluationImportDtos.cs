namespace FitnessAnalytics.Server.Dtos.Evaluations;

public sealed record EvaluationImportItem(int Row, SaveEvaluationRequest Evaluation);

public sealed record EvaluationImportError(int Row, string Message);

public sealed class EvaluationImportPreview
{
    public List<EvaluationImportItem> Items { get; } = new();
    public List<EvaluationImportError> Errors { get; } = new();
    public bool IsValid => Items.Count > 0 && Errors.Count == 0;
}
