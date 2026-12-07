namespace FitnessAnalytics.Server.Dtos.MealLogs;

// Resultado de marcar uma refeição como concluída
public class MealCompletionResponse
{
    public int MealId { get; set; }

    // Dia da conclusão (sempre hoje)
    public DateOnly Date { get; set; }

    // Momento em que foi marcada (UTC)
    public DateTime CompletedAt { get; set; }
}
public class MealAdherenceResponse
{
    public int Days { get; set; }
    public DateOnly From { get; set; }
    public DateOnly To { get; set; }

    // Refeições da dieta ativa (planejadas por dia)
    public int MealsPerDay { get; set; }

    // Um item por dia, do mais antigo para o mais recente (o último é hoje)
    public List<MealAdherenceDay> Daily { get; set; } = new();

    // Totais dos dias encerrados e do dia de hoje, se concluído
    public MealAdherenceSummary Summary { get; set; } = new();
}

public class MealAdherenceDay
{
    public DateOnly Date { get; set; }
    public int Planned { get; set; }
    public int Completed { get; set; }
    public bool IsToday { get; set; }
    public bool IsCompleted => Planned > 0 && Completed == Planned;
}

public class MealAdherenceSummary
{
    public int Planned { get; set; }
    public int Completed { get; set; }

    // Planejadas que não foram concluídas
    public int Pending { get; set; }

    public int EligibleDays { get; set; }
    public int CompletedDays { get; set; }

    // Percentual de dias com todas as refeições concluídas.
    public int? Percent { get; set; }
}
