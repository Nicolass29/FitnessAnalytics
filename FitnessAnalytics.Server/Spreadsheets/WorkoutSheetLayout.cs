
namespace FitnessAnalytics.Server.Spreadsheets;

// Formato da planilha de importação de treinos.
// Exportação, validação e importação devem utilizar esta classe.
public static class WorkoutSheetLayout
{
    // ---------------------------------------------------------------
    // Nomes das abas
    // ---------------------------------------------------------------
    public const string InstructionsSheet = "Instruções";
    public const string WorkoutsSheet = "Treinos";
    public const string ExercisesSheet = "Exercícios";

    // ---------------------------------------------------------------
    // Aba "Treinos"
    // ---------------------------------------------------------------
    public const string WorkoutNameHeader = "Nome do treino";
    public const string FocusHeader = "Foco";

    public const int WorkoutsHeaderRow = 1;
    public const int WorkoutsFirstDataRow = 2;

    public const int WorkoutNameColumn = 1;
    public const int FocusColumn = 2;

    // ---------------------------------------------------------------
    // Aba "Exercícios"
    // ---------------------------------------------------------------

    // Cabeçalhos
    public const string ExerciseWorkoutHeader = "Treino";
    public const string ExerciseNameHeader = "Exercício";
    public const string ExerciseTypeHeader = "Tipo";

    // Musculação
    public const string TargetSetsHeader = "Séries";
    public const string TargetRepsHeader = "Repetições";
    public const string RestSecondsHeader = "Descanso (segundos)";

    // Cardio
    public const string TargetDurationHeader = "Duração (minutos)";
    public const string TargetDistanceHeader = "Distância (km)";
    public const string TargetSpeedHeader = "Velocidade (km/h)";
    public const string TargetInclineHeader = "Inclinação (%)";

    // Ordem
    public const string SortOrderHeader = "Ordem";

    internal static readonly string[] ExerciseHeaders =
    [
        ExerciseWorkoutHeader, ExerciseNameHeader, ExerciseTypeHeader, TargetSetsHeader, TargetRepsHeader,
        RestSecondsHeader, TargetDurationHeader, TargetDistanceHeader, TargetSpeedHeader, TargetInclineHeader,
        SortOrderHeader
    ];

    // Linhas
    public const int ExercisesHeaderRow = 1;
    public const int ExercisesFirstDataRow = 2;

    // Colunas
    public const int ExerciseWorkoutColumn = 1;
    public const int ExerciseNameColumn = 2;
    public const int ExerciseTypeColumn = 3;

    // Musculação
    public const int TargetSetsColumn = 4;
    public const int TargetRepsColumn = 5;
    public const int RestSecondsColumn = 6;

    // Cardio
    public const int TargetDurationColumn = 7;
    public const int TargetDistanceColumn = 8;
    public const int TargetSpeedColumn = 9;
    public const int TargetInclineColumn = 10;

    // Ordem
    public const int SortOrderColumn = 11;

    // ---------------------------------------------------------------
    // Tipos de exercícios
    // ---------------------------------------------------------------
    public const string StrengthType = "Strength";
    public const string CardioType = "Cardio";

    // ---------------------------------------------------------------
    // Limites conforme os models
    // ---------------------------------------------------------------

    public const int WorkoutNameMaxLength = 60;
    public const int FocusMaxLength = 120;
    public const int ExerciseNameMaxLength = 120;
    public const int TargetRepsMaxLength = 20;

    // Musculação
    public const int MinimumTargetSets = 1;
    public const int MaximumTargetSets = 20;

    public const int MinimumRestSeconds = 0;
    public const int MaximumRestSeconds = 600;

    // Cardio
    public const int MinimumDurationMinutes = 1;
    public const int MaximumDurationMinutes = 1440;

    public const decimal MinimumDistanceKm = 0;
    public const decimal MaximumDistanceKm = 999;

    public const decimal MinimumSpeedKmh = 0;
    public const decimal MaximumSpeedKmh = 999;

    public const decimal MinimumInclinePercent = 0;
    public const decimal MaximumInclinePercent = 100;

    // Ordem
    public const int MinimumSortOrder = 1;
}
