namespace FitnessAnalytics.Server.Dtos.Workouts;

// Um treino do plano (Treino A, B, C...) com seus exercícios
public class WorkoutResponse
{
    public int Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public string? Focus { get; set; }

    // Já vêm na ordem definida no plano
    public List<WorkoutExerciseResponse> Exercises { get; set; } = new();
    public DateTime CreatedAt { get; set; }
    public int VersionId { get; set; }
    public int VersionNumber { get; set; }
    public DateTimeOffset VersionCreatedAt { get; set; }
}

// Um exercício dentro de um treino, com a meta planejada
public class WorkoutExerciseResponse
{
    // Id do item dentro do treino (serve de chave estável na lista da tela)
    public int Id { get; set; }

    // Id do exercício no catálogo (é o que identifica as séries registradas)
    public int ExerciseId { get; set; }

    public string Name { get; set; } = string.Empty;
    public string? MuscleGroup { get; set; }
    public string Type { get; set; } = string.Empty;

    public int TargetSets { get; set; }

    // Ex.: "8-10" ou "12"
    public string TargetReps { get; set; } = string.Empty;

    // Descanso em segundos (a tela formata como "90s")
    public int? RestSeconds { get; set; }

    // Data da última sessão registrada para este exercício.
    public DateOnly? LastPerformedAt { get; set; }

    // Séries registradas na última sessão deste exercício.
    public List<LastSetResponse> LastSets { get; set; } = new();
    public int? TargetDurationSeconds { get; set; }
    public decimal? TargetDistanceKm { get; set; }
    public decimal? TargetSpeedKmh { get; set; }
    public decimal? TargetInclinePercent { get; set; }
}
