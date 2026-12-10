using System.ComponentModel.DataAnnotations;

namespace FitnessAnalytics.Server.Dtos.Users;

// Dados que o usuário pode editar no próprio perfil.
public class UpdateProfileRequest : IValidatableObject
{
    [Required(ErrorMessage = "O nome é obrigatório.")]
    [StringLength(120, ErrorMessage = "O nome pode ter no máximo 120 caracteres.")]
    public string Name { get; set; } = string.Empty;

    [EmailAddress(ErrorMessage = "Informe um e-mail de contato válido.")]
    [StringLength(200)]
    public string? ContactEmail { get; set; }

    [RegularExpression("^(maintain-weight|lose-weight|gain-weight|reduce-body-fat|gain-muscle)$",
        ErrorMessage = "Selecione um objetivo válido.")]
    public string? FitnessGoal { get; set; }

    [Range(20, 400, ErrorMessage = "O peso deve estar entre 20 e 400 kg.")]
    public decimal? WeightKg { get; set; }

    public DateOnly? BirthDate { get; set; }

    // Valores aceitos: male, female, other
    [RegularExpression("^(?i)(male|female|other)$",
        ErrorMessage = "Sexo deve ser 'male', 'female' ou 'other'.")]
    public string? Sex { get; set; }

    // Altura em metros (ex.: 1.87)
    [Range(0.5, 2.8, ErrorMessage = "A altura deve estar entre 0,50 m e 2,80 m.")]
    public decimal? HeightM { get; set; }

    public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
    {
        if (BirthDate > DateOnly.FromDateTime(DateTime.Today))
            yield return new ValidationResult("A data de nascimento não pode estar no futuro.", [nameof(BirthDate)]);
    }
}

// Dados devolvidos pela API
public class UserResponse
{
    public int Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public DateOnly? BirthDate { get; set; }
    public int? Age { get; set; }
    public string? Sex { get; set; }
    public decimal? HeightM { get; set; }
    public DateTime CreatedAt { get; set; }
    public string? ContactEmail { get; set; }
    public bool CanEditContactEmail { get; set; }
    public string? FitnessGoal { get; set; }
    public decimal? WeightKg { get; set; }
    public bool OnboardingCompleted { get; set; }
    public bool ProfileComplete { get; set; }
}
