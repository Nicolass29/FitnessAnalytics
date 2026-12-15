namespace FitnessAnalytics.Server.Dtos.BodyAnalysis;

public class BodyAnalysisResponse
{
    public AnalysisProfile Profile { get; set; } = new();

    // Data da avaliação mais recente (nula se não houver nenhuma)
    public DateOnly? EvaluationDate { get; set; }

    public Indicator? Bmi { get; set; }
    public Indicator? BodyFat { get; set; }
    public Indicator? MuscleMass { get; set; }
    public Indicator? Waist { get; set; }
    public BasalMetabolismIndicator? BasalMetabolism { get; set; }

    // Interpretação geral, na ordem em que deve ser exibida
    public List<Insight> Insights { get; set; } = new();

    // Campos opcionais que faltam para as estimativas: ageYears, sex e heightM.
    public List<string> MissingProfileFields { get; set; } = new();
}

public class AnalysisProfile
{
    public int? Age { get; set; }
    public string? Sex { get; set; }
    public decimal? HeightM { get; set; }
}

public class Indicator
{
    public decimal Value { get; set; }

    // Data da avaliação de onde veio o valor
    public DateOnly Date { get; set; }

    // Nula quando não é possível classificar (ex.: perfil incompleto)
    public string? Classification { get; set; }

    // "success", "warning" ou "neutral"
    public string Status { get; set; } = "neutral";

    public string? Description { get; set; }
}

public class BasalMetabolismIndicator : Indicator
{
    // Verdadeiro quando o valor foi calculado pela fórmula e não informado
    public bool IsEstimated { get; set; }
}

public class Insight
{
    // "success" ou "warning"
    public string Status { get; set; } = "success";
    public string Title { get; set; } = string.Empty;
    public string Message { get; set; } = string.Empty;
}