using System.ComponentModel.DataAnnotations.Schema;
using Microsoft.AspNetCore.Identity;

namespace FitnessAnalytics.Server.Models;

public enum Sex
{
    Male = 1,
    Female = 2,
    Other = 3
}

// ---------------------------------------------------------------
// USUÁRIO
// ---------------------------------------------------------------

[Table("users")]
public class User : IdentityUser<int>
{
    public string Name { get; set; } = string.Empty;
    public string? ContactEmail { get; set; }
    public string? FitnessGoal { get; set; }
    public bool OnboardingCompleted { get; set; }
    public bool MeasurementsImported { get; set; }
    public bool WorkoutsImported { get; set; }
    public string? AvatarUrl { get; set; }
    public DateOnly? BirthDate { get; set; }
    public Sex? Sex { get; set; }
    public decimal? HeightM { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    public static bool HasRequiredProfile(DateOnly? birthDate, Sex? sex, decimal? height, DateOnly today) =>
        birthDate is not null && birthDate <= today &&
        sex is Models.Sex.Male or Models.Sex.Female or Models.Sex.Other &&
        height is >= 0.5m and <= 2.8m;

    public string? GetContactEmail() => ContactEmail ?? Email;

    public bool HasCompleteOnboarding(decimal? weightKg, DateOnly today) =>
        HasRequiredProfile(BirthDate, Sex, HeightM, today) &&
        !string.IsNullOrWhiteSpace(Name) && !string.IsNullOrWhiteSpace(GetContactEmail()) &&
        !string.IsNullOrWhiteSpace(FitnessGoal) && weightKg is >= 20m and <= 400m;

    public List<BodyEvaluation> Evaluations { get; set; } = new();
    public List<Diet> Diets { get; set; } = new();
    public List<Workout> Workouts { get; set; } = new();
    public List<WorkoutSession> WorkoutSessions { get; set; } = new();
}

public sealed class UserIdentity
{
    public required string Issuer { get; set; }
    public required string Subject { get; set; }
    public int UserId { get; set; }
    public required User User { get; set; }
}

// ---------------------------------------------------------------
// PESO E MEDIDAS
// Só data e peso são obrigatórios (igual ao formulário do front).
// IMC e metabolismo basal podem ser calculados no back; ficam
// opcionais aqui para aceitar valores vindos do Excel/manual.
// ---------------------------------------------------------------
public class BodyEvaluation
{
    public int Id { get; set; }
    public int UserId { get; set; }
    public User User { get; set; } = null!;

    public DateOnly Date { get; set; }
    public decimal WeightKg { get; set; }
    public bool IsProfileWeightOnly { get; set; }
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

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}

// ---------------------------------------------------------------
// DIETA
// ---------------------------------------------------------------
public class Diet
{
    public int Id { get; set; }
    public int UserId { get; set; }
    public User User { get; set; } = null!;

    public string Goal { get; set; } = string.Empty;
    public int DailyCalories { get; set; }
    public int ProteinGoalG { get; set; }

    public bool IsActive { get; set; } = true;

    public DateTime? ArchivedAt { get; set; }

    public List<Meal> Meals { get; set; } = new();
}

public class Meal
{
    public int Id { get; set; }
    public int DietId { get; set; }
    public Diet Diet { get; set; } = null!;

    public string Name { get; set; } = string.Empty;
    public TimeOnly Time { get; set; }
    public int SortOrder { get; set; }

    public List<MealFood> Foods { get; set; } = new();
    public List<MealLog> Logs { get; set; } = new();
}

public class MealFood
{
    public int Id { get; set; }
    public int MealId { get; set; }
    public Meal Meal { get; set; } = null!;

    // Ex.: "3 ovos mexidos". Se depois quiser calcular macros,
    // dá para quebrar em alimento + quantidade + unidade.
    public string Description { get; set; } = string.Empty;
    public int SortOrder { get; set; }
}

// Registro de refeição concluída (botão "Enviar" + gráfico de adesão).
// Uma refeição só pode ser concluída uma vez por dia.
public class MealLog
{
    public int Id { get; set; }
    public int MealId { get; set; }
    public Meal Meal { get; set; } = null!;

    public DateOnly Date { get; set; }
    public DateTime CompletedAt { get; set; } = DateTime.UtcNow;
}

// ---------------------------------------------------------------
// TREINO
// ---------------------------------------------------------------

// Catálogo de exercícios, para comparar a carga do mesmo exercício
// ao longo do tempo, mesmo em treinos diferentes.
public class Exercise
{
    public int Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public string? MuscleGroup { get; set; }
    public string Type { get; set; } = "Strength";
}

// Treino A, B, C...
public class Workout
{
    public int Id { get; set; }

    public int UserId { get; set; }
    public User User { get; set; } = null!;

    public string Name { get; set; } = string.Empty;
    public string? Focus { get; set; }

    public bool IsActive { get; set; } = true;

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    public List<WorkoutExercise> Exercises { get; set; } = new();
    public List<WorkoutVersion> Versions { get; set; } = new();
}

// O que está planejado em cada treino (meta, não o realizado)
public class WorkoutExercise
{
    public int Id { get; set; }
    public int WorkoutId { get; set; }
    public Workout Workout { get; set; } = null!;
    public int ExerciseId { get; set; }
    public Exercise Exercise { get; set; } = null!;

    public int TargetSets { get; set; }
    public string TargetReps { get; set; } = string.Empty; // "8-10"
    public int RestSeconds { get; set; }
    public int SortOrder { get; set; }
    public int? TargetDurationSeconds { get; set; }

    public decimal? TargetDistanceKm { get; set; }

    public decimal? TargetSpeedKmh { get; set; }

    public decimal? TargetInclinePercent { get; set; }
}

// Um treino realizado em determinado dia
public class WorkoutSession
{
    public int Id { get; set; }
    public int UserId { get; set; }
    public User User { get; set; } = null!;
    public int WorkoutId { get; set; }
    public Workout Workout { get; set; } = null!;

    public DateOnly Date { get; set; }
    public DateTime? FinishedAt { get; set; }

    public List<SetLog> Sets { get; set; } = new();
    public int? WorkoutVersionId { get; set; }
    public WorkoutVersion? WorkoutVersion { get; set; }
}

// Série registrada: "série 1, 10 kg, 10 reps"
public class SetLog
{
    public int Id { get; set; }

    public int SessionId { get; set; }
    public WorkoutSession Session { get; set; } = null!;

    public int ExerciseId { get; set; }
    public Exercise Exercise { get; set; } = null!;

    // Musculação
    public int? SetNumber { get; set; }
    public decimal? WeightKg { get; set; }
    public int? Reps { get; set; }

    // Cardio
    public int? DurationSeconds { get; set; }
    public decimal? DistanceKm { get; set; }
    public decimal? AverageSpeedKmh { get; set; }
    public decimal? InclinePercent { get; set; }
}

public class WorkoutVersion
{
    public int Id { get; set; }

    public int WorkoutId { get; set; }
    public Workout Workout { get; set; } = null!;

    public int VersionNumber { get; set; }

    public bool IsCurrent { get; set; } = true;

    public DateTimeOffset CreatedAt { get; set; } = DateTimeOffset.UtcNow;

    public List<WorkoutVersionExercise> Exercises { get; set; } = new();
}

public class WorkoutVersionExercise
{
    public int Id { get; set; }

    public int WorkoutVersionId { get; set; }
    public WorkoutVersion WorkoutVersion { get; set; } = null!;

    public int ExerciseId { get; set; }
    public Exercise Exercise { get; set; } = null!;

    // Musculação
    public int TargetSets { get; set; }

    public string TargetReps { get; set; } = string.Empty;

    public int RestSeconds { get; set; }

    public int SortOrder { get; set; }

    // Cardio
    public int? TargetDurationSeconds { get; set; }

    public decimal? TargetDistanceKm { get; set; }

    public decimal? TargetSpeedKmh { get; set; }

    public decimal? TargetInclinePercent { get; set; }
}
