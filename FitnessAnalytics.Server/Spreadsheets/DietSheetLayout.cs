namespace FitnessAnalytics.Server.Spreadsheets;

// Formato da planilha de dieta.
// O modelo, a exportação e a importação usam esta classe, para os três
// concordarem sobre onde cada dado fica. Mudou o formato? Muda só aqui.
public static class DietSheetLayout
{
    // Nomes das abas
    public const string InstructionsSheet = "Instruções";
    public const string DietSheet = "Dieta";
    public const string MealsSheet = "Refeições";

    // Aba "Dieta": rótulos na coluna A e valores na coluna B
    public const string GoalLabel = "Objetivo";
    public const string CaloriesLabel = "Calorias diárias (kcal)";
    public const string ProteinLabel = "Meta de proteína (g)";

    public const int DietHeaderRow = 1;
    public const int GoalRow = 2;
    public const int CaloriesRow = 3;
    public const int ProteinRow = 4;

    // Aba "Refeições": uma linha por alimento
    public const string MealHeader = "Refeição";
    public const string TimeHeader = "Horário";
    public const string FoodHeader = "Alimento";

    public const int MealsHeaderRow = 1;
    public const int MealsFirstDataRow = 2;

    public const int MealColumn = 1;
    public const int TimeColumn = 2;
    public const int FoodColumn = 3;

    // Mesmos limites das colunas do banco
    public const int MealNameMaxLength = 80;
    public const int FoodMaxLength = 200;
    public const int GoalMaxLength = 80;

    // Formato de horário exibido na planilha
    public const string TimeFormat = "HH:mm";
}