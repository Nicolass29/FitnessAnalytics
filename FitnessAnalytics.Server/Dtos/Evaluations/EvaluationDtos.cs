using System.ComponentModel.DataAnnotations;

namespace FitnessAnalytics.Server.Dtos.Evaluations;

// Dados enviados pelo front para criar ou atualizar uma avaliação.
// Só data e peso são obrigatórios, igual ao formulário.
public class SaveEvaluationRequest : IValidatableObject
{
    [Required(ErrorMessage = "A data da avaliação é obrigatória.")]
    public DateOnly? Date { get; set; }

    [Required(ErrorMessage = "O peso é obrigatório.")]
    [Range(20, 400, ErrorMessage = "O peso deve estar entre 20 e 400 kg.")]
    public decimal? WeightKg { get; set; }

    [Range(1, 75, ErrorMessage = "A gordura corporal deve estar entre 1% e 75%.")]
    public decimal? BodyFatPct { get; set; }

    [Range(5, 200, ErrorMessage = "A massa muscular deve estar entre 5 e 200 kg.")]
    public decimal? MuscleMassKg { get; set; }

    [Range(20, 300, ErrorMessage = "A cintura deve estar entre 20 e 300 cm.")]
    public decimal? WaistCm { get; set; }

    // Se não for informado, o back calcula a partir do peso e da altura do perfil
    [Range(5, 99, ErrorMessage = "O IMC deve estar entre 5 e 99.")]
    public decimal? Bmi { get; set; }

    [Range(500, 6000, ErrorMessage = "O metabolismo basal deve estar entre 500 e 6000 kcal.")]
    public int? BasalMetabolism { get; set; }

    // Validação que envolve a lógica do dado (não só limites numéricos)
    public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
    {
        var today = DateOnly.FromDateTime(DateTime.Today);

        if (Date is not null && Date.Value > today)
        {
            yield return new ValidationResult(
                "A data da avaliação não pode ser no futuro.",
                new[] { nameof(Date) });
        }
    }
}

// Dados devolvidos pela API
public class EvaluationResponse
{
    public int Id { get; set; }
    public bool IsProfileWeightOnly { get; set; }
    public DateOnly Date { get; set; }
    public decimal WeightKg { get; set; }
    public decimal? BodyFatPct { get; set; }
    public decimal? MuscleMassKg { get; set; }
    public decimal? WaistCm { get; set; }
    public decimal? Bmi { get; set; }
    public int? BasalMetabolism { get; set; }
    public DateTime CreatedAt { get; set; }
}
// Uma métrica dos cards (peso, gordura, músculo ou cintura)
public class MetricSummary
{
    // Valor mais recente informado para esta medida
    public decimal Value { get; set; }

    // Data da avaliação de onde veio o valor
    public DateOnly Date { get; set; }

    // Valor atual menos o de referência (negativo = diminuiu).
    // Nulo quando não há avaliação de referência.
    public decimal? Variation { get; set; }

    // Data da avaliação usada como referência
    public DateOnly? ComparedWith { get; set; }
}

// Cada métrica é nula se o usuário ainda nunca informou aquela medida
public class EvaluationSummaryResponse
{
    public MetricSummary? Weight { get; set; }
    public MetricSummary? BodyFat { get; set; }
    public MetricSummary? MuscleMass { get; set; }
    public MetricSummary? Waist { get; set; }
}


// Um ponto de um gráfico de evolução
public class EvolutionPoint
{
    public DateOnly Date { get; set; }
    public decimal Value { get; set; }
}

// As quatro séries dos gráficos, da mais antiga para a mais recente
public class EvaluationEvolutionResponse
{
    public int Months { get; set; }
    public DateOnly From { get; set; }
    public DateOnly To { get; set; }

    public List<EvolutionPoint> Weight { get; set; } = new();
    public List<EvolutionPoint> BodyFat { get; set; } = new();
    public List<EvolutionPoint> MuscleMass { get; set; } = new();
    public List<EvolutionPoint> Waist { get; set; } = new();
}
