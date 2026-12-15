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

    [Range(0, 130, ErrorMessage = "Informe a idade na avaliação em anos completos, de 0 a 130.")]
    public int? AgeYears
    {
        get => _ageYears;
        set
        {
            _ageYears = value;
            AgeYearsProvided = true;
        }
    }

    private int? _ageYears;
    internal bool AgeYearsProvided { get; private set; }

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

    [Range(1, 300, ErrorMessage = "Cabeça fora do intervalo aceito.")]
    public decimal? HeadCm { get; set; }

    [Range(1, 300, ErrorMessage = "Pescoço fora do intervalo aceito.")]
    public decimal? NeckCm { get; set; }

    [Range(1, 300, ErrorMessage = "Ombros fora do intervalo aceito.")]
    public decimal? ShoulderCm { get; set; }

    [Range(1, 300, ErrorMessage = "Peito fora do intervalo aceito.")]
    public decimal? ChestCm { get; set; }

    [Range(1, 300, ErrorMessage = "Quadril fora do intervalo aceito.")]
    public decimal? HipCm { get; set; }

    [Range(1, 300, ErrorMessage = "Braço esquerdo fora do intervalo aceito.")]
    public decimal? LeftArmCm { get; set; }

    [Range(1, 300, ErrorMessage = "Braço direito fora do intervalo aceito.")]
    public decimal? RightArmCm { get; set; }

    [Range(1, 300, ErrorMessage = "Coxa esquerda fora do intervalo aceito.")]
    public decimal? LeftThighCm { get; set; }

    [Range(1, 300, ErrorMessage = "Coxa direita fora do intervalo aceito.")]
    public decimal? RightThighCm { get; set; }

    [Range(1, 300, ErrorMessage = "Panturrilha esquerda fora do intervalo aceito.")]
    public decimal? LeftCalfCm { get; set; }

    [Range(1, 300, ErrorMessage = "Panturrilha direita fora do intervalo aceito.")]
    public decimal? RightCalfCm { get; set; }

    [Range(0, 400, ErrorMessage = "Massa magra fora do intervalo aceito.")]
    public decimal? LeanMassKg { get; set; }

    [Range(0, 400, ErrorMessage = "Massa gorda fora do intervalo aceito.")]
    public decimal? FatMassKg { get; set; }

    [RegularExpression("^(ectomorfo|mesomorfo|endomorfo)$", ErrorMessage = "Selecione um biotipo válido.")]
    public string? BodyType { get; set; }

    // Validação que envolve a lógica do dado (não só limites numéricos)
    public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
    {
        if (WeightKg is decimal weight && (LeanMassKg > weight || FatMassKg > weight))
            yield return new ValidationResult("A massa magra e a massa gorda devem ser menores ou iguais ao peso corporal.",
                [nameof(LeanMassKg), nameof(FatMassKg)]);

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
    public int? AgeYears { get; set; }
    public DateOnly Date { get; set; }
    public decimal WeightKg { get; set; }
    public decimal? BodyFatPct { get; set; }
    public decimal? MuscleMassKg { get; set; }
    public decimal? WaistCm { get; set; }
    public decimal? Bmi { get; set; }
    public int? BasalMetabolism { get; set; }
    public decimal? HeadCm { get; set; }
    public decimal? NeckCm { get; set; }
    public decimal? ShoulderCm { get; set; }
    public decimal? ChestCm { get; set; }
    public decimal? HipCm { get; set; }
    public decimal? LeftArmCm { get; set; }
    public decimal? RightArmCm { get; set; }
    public decimal? LeftThighCm { get; set; }
    public decimal? RightThighCm { get; set; }
    public decimal? LeftCalfCm { get; set; }
    public decimal? RightCalfCm { get; set; }
    public decimal? LeanMassKg { get; set; }
    public decimal? FatMassKg { get; set; }
    public string? BodyType { get; set; }
    public IReadOnlyList<string> EstimatedFields { get; set; } = [];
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
    public MetricSummary? LeanMass { get; set; }
    public MetricSummary? FatMass { get; set; }
    public MetricSummary? BasalMetabolism { get; set; }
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
