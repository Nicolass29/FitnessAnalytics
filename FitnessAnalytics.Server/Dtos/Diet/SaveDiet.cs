using System.ComponentModel.DataAnnotations;
namespace FitnessAnalytics.Server.Dtos.Diet;

public class DietResponse
{
    public int Id { get; set; }
    public string Goal { get; set; } = string.Empty;
    public int DailyCalories { get; set; }
    public int? ProteinGoalG { get; set; }
    public List<MealResponse> Meals { get; set; } = new();
    public bool IsActive { get; set; } = true;
}

public class MealResponse
{
    public int Id { get; set; }
    public string Name { get; set; } = string.Empty;

    // Formato "HH:mm" (ex.: "07:00"), igual ao que o front exibe
    public string Time { get; set; } = string.Empty;

    // Se a refeição já foi concluída hoje (vem da tabela meal_logs)
    public bool CompletedToday { get; set; }

    public List<MealFoodResponse> Foods { get; set; } = new();
}

public class MealFoodResponse
{
    public int Id { get; set; }

    // Ex.: "3 ovos mexidos"
    public string Description { get; set; } = string.Empty;
}
