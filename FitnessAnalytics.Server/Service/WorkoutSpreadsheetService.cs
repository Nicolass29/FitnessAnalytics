
using ClosedXML.Excel;
using FitnessAnalytics.Server.Service;
using FitnessAnalytics.Server.Spreadsheets;

namespace FitnessAnalytics.Server.Services;

public class WorkoutSpreadsheetService : IWorkoutSpreadsheetService
{
    // Verde do app (emerald-500)
    private static readonly XLColor HeaderColor =
        XLColor.FromHtml("#10B981");

    public byte[] BuildTemplate()
    {
        using var workbook = new XLWorkbook();

        // A ordem de criação define a ordem das abas.
        BuildInstructionsSheet(workbook);
        BuildWorkoutsSheet(workbook);
        BuildExercisesSheet(workbook);

        using var stream = new MemoryStream();
        workbook.SaveAs(stream);

        return stream.ToArray();
    }

    // ---------------------------------------------------------------
    // Aba "Instruções"
    // ---------------------------------------------------------------
    private static void BuildInstructionsSheet(XLWorkbook workbook)
    {
        var sheet = workbook.Worksheets.Add(
            WorkoutSheetLayout.InstructionsSheet);

        var lines = new[]
        {
            "Como preencher o modelo de treinos",
            "",
            $"1. Aba \"{WorkoutSheetLayout.WorkoutsSheet}\": cadastre o nome e o foco de cada treino.",
            $"2. Aba \"{WorkoutSheetLayout.ExercisesSheet}\": informe os exercícios pertencentes a cada treino.",
            "3. O nome do treino deve ser igual nas duas abas.",
            "4. Informe uma linha para cada exercício.",
            "5. O tipo deve ser Strength (musculação) ou Cardio.",
            "6. Para Strength, informe séries, repetições e descanso.",
            "7. Para Cardio, informe a duração em minutos.",
            "8. Distância, velocidade e inclinação são opcionais para Cardio.",
            "9. Não preencha os campos de musculação nos exercícios de Cardio.",
            "10. Não preencha os campos de cardio nos exercícios de musculação.",
            "11. A ordem define a posição do exercício dentro do treino.",
            "12. Não repita exercícios dentro do mesmo treino.",
            "13. A duração deve ser informada em minutos.",
            "14. As linhas de exemplo mostram o formato. Apague ou substitua todas pelas suas.",
            "15. Ao enviar a planilha, você verá uma prévia com os possíveis erros antes de salvar.",
            "16. O sistema controla automaticamente o status dos treinos e suas versões.",
            "17. Se um treino existente sofrer alterações, o sistema criará uma nova versão.",
            "18. Treinos sem alterações manterão sua versão atual.",
            "",
            "Atenção: a importação cria os treinos e seus exercícios planejados.",
            "Ela não registra sessões ou atividades realizadas."
        };

        for (var i = 0; i < lines.Length; i++)
        {
            sheet.Cell(i + 1, 1).SetValue(lines[i]);
        }

        sheet.Cell(1, 1).Style.Font.Bold = true;
        sheet.Cell(1, 1).Style.Font.FontSize = 14;

        sheet.Column(1).Width = 110;
        sheet.Column(1).Style.Alignment.WrapText = true;
    }

    // ---------------------------------------------------------------
    // Aba "Treinos"
    // ---------------------------------------------------------------
    private static void BuildWorkoutsSheet(XLWorkbook workbook)
    {
        var sheet = workbook.Worksheets.Add(
            WorkoutSheetLayout.WorkoutsSheet);

        sheet.Cell(
            WorkoutSheetLayout.WorkoutsHeaderRow,
            WorkoutSheetLayout.WorkoutNameColumn)
            .SetValue(WorkoutSheetLayout.WorkoutNameHeader);

        sheet.Cell(
            WorkoutSheetLayout.WorkoutsHeaderRow,
            WorkoutSheetLayout.FocusColumn)
            .SetValue(WorkoutSheetLayout.FocusHeader);

        StyleHeader(
            sheet.Range(
                WorkoutSheetLayout.WorkoutsHeaderRow,
                1,
                WorkoutSheetLayout.WorkoutsHeaderRow,
                2));

        // Exemplos de treinos
        var examples = new (string Name, string Focus)[]
        {
            ("Treino A", "Peito e tríceps"),
            ("Treino B", "Costas e bíceps"),
            ("Treino C", "Pernas, ombros e cardio")
        };

        var row = WorkoutSheetLayout.WorkoutsFirstDataRow;

        foreach (var workout in examples)
        {
            sheet.Cell(row, WorkoutSheetLayout.WorkoutNameColumn)
                .SetValue(workout.Name);

            sheet.Cell(row, WorkoutSheetLayout.FocusColumn)
                .SetValue(workout.Focus);

            row++;
        }

        sheet.Column(WorkoutSheetLayout.WorkoutNameColumn).Width = 24;
        sheet.Column(WorkoutSheetLayout.FocusColumn).Width = 32;

        sheet.SheetView.FreezeRows(
            WorkoutSheetLayout.WorkoutsHeaderRow);
    }

    // ---------------------------------------------------------------
    // Aba "Exercícios"
    // ---------------------------------------------------------------
    private static void BuildExercisesSheet(XLWorkbook workbook)
    {
        var sheet = workbook.Worksheets.Add(
            WorkoutSheetLayout.ExercisesSheet);

        // Cabeçalhos
        var headers = new[]
        {
            WorkoutSheetLayout.ExerciseWorkoutHeader,
            WorkoutSheetLayout.ExerciseNameHeader,
            WorkoutSheetLayout.ExerciseTypeHeader,
            WorkoutSheetLayout.TargetSetsHeader,
            WorkoutSheetLayout.TargetRepsHeader,
            WorkoutSheetLayout.RestSecondsHeader,
            WorkoutSheetLayout.TargetDurationHeader,
            WorkoutSheetLayout.TargetDistanceHeader,
            WorkoutSheetLayout.TargetSpeedHeader,
            WorkoutSheetLayout.TargetInclineHeader,
            WorkoutSheetLayout.SortOrderHeader
        };

        for (var i = 0; i < headers.Length; i++)
        {
            sheet.Cell(
                WorkoutSheetLayout.ExercisesHeaderRow,
                i + 1)
                .SetValue(headers[i]);
        }

        StyleHeader(
            sheet.Range(
                WorkoutSheetLayout.ExercisesHeaderRow,
                1,
                WorkoutSheetLayout.ExercisesHeaderRow,
                headers.Length));

        // Exemplos de exercícios.
        var examples = new[]
        {
            // Treino A - Peito e tríceps
            new
            {
                Workout = "Treino A",
                Exercise = "Supino reto",
                Type = "Strength",
                Sets = (int?)4,
                Reps = "8-10",
                Rest = (int?)90,
                Duration = (decimal?)null,
                Distance = (decimal?)null,
                Speed = (decimal?)null,
                Incline = (decimal?)null,
                Order = 1
            },
            new
            {
                Workout = "Treino A",
                Exercise = "Supino inclinado com halteres",
                Type = "Strength",
                Sets = (int?)3,
                Reps = "10-12",
                Rest = (int?)90,
                Duration = (decimal?)null,
                Distance = (decimal?)null,
                Speed = (decimal?)null,
                Incline = (decimal?)null,
                Order = 2
            },
            new
            {
                Workout = "Treino A",
                Exercise = "Crucifixo na máquina",
                Type = "Strength",
                Sets = (int?)3,
                Reps = "12",
                Rest = (int?)60,
                Duration = (decimal?)null,
                Distance = (decimal?)null,
                Speed = (decimal?)null,
                Incline = (decimal?)null,
                Order = 3
            },
            new
            {
                Workout = "Treino A",
                Exercise = "Tríceps na polia",
                Type = "Strength",
                Sets = (int?)3,
                Reps = "10-12",
                Rest = (int?)60,
                Duration = (decimal?)null,
                Distance = (decimal?)null,
                Speed = (decimal?)null,
                Incline = (decimal?)null,
                Order = 4
            },

            // Treino B - Costas e bíceps
            new
            {
                Workout = "Treino B",
                Exercise = "Puxada frontal",
                Type = "Strength",
                Sets = (int?)4,
                Reps = "10-12",
                Rest = (int?)90,
                Duration = (decimal?)null,
                Distance = (decimal?)null,
                Speed = (decimal?)null,
                Incline = (decimal?)null,
                Order = 1
            },
            new
            {
                Workout = "Treino B",
                Exercise = "Remada curvada",
                Type = "Strength",
                Sets = (int?)4,
                Reps = "8-10",
                Rest = (int?)90,
                Duration = (decimal?)null,
                Distance = (decimal?)null,
                Speed = (decimal?)null,
                Incline = (decimal?)null,
                Order = 2
            },
            new
            {
                Workout = "Treino B",
                Exercise = "Rosca direta",
                Type = "Strength",
                Sets = (int?)3,
                Reps = "10-12",
                Rest = (int?)60,
                Duration = (decimal?)null,
                Distance = (decimal?)null,
                Speed = (decimal?)null,
                Incline = (decimal?)null,
                Order = 3
            },

            // Treino C - Pernas, ombros e cardio
            new
            {
                Workout = "Treino C",
                Exercise = "Agachamento livre",
                Type = "Strength",
                Sets = (int?)4,
                Reps = "8-10",
                Rest = (int?)120,
                Duration = (decimal?)null,
                Distance = (decimal?)null,
                Speed = (decimal?)null,
                Incline = (decimal?)null,
                Order = 1
            },
            new
            {
                Workout = "Treino C",
                Exercise = "Leg press",
                Type = "Strength",
                Sets = (int?)3,
                Reps = "10-12",
                Rest = (int?)90,
                Duration = (decimal?)null,
                Distance = (decimal?)null,
                Speed = (decimal?)null,
                Incline = (decimal?)null,
                Order = 2
            },
            new
            {
                Workout = "Treino C",
                Exercise = "Desenvolvimento com halteres",
                Type = "Strength",
                Sets = (int?)3,
                Reps = "10-12",
                Rest = (int?)60,
                Duration = (decimal?)null,
                Distance = (decimal?)null,
                Speed = (decimal?)null,
                Incline = (decimal?)null,
                Order = 3
            },
            new
            {
                Workout = "Treino C",
                Exercise = "Elevação lateral",
                Type = "Strength",
                Sets = (int?)3,
                Reps = "12-15",
                Rest = (int?)60,
                Duration = (decimal?)null,
                Distance = (decimal?)null,
                Speed = (decimal?)null,
                Incline = (decimal?)null,
                Order = 4
            },
            new
            {
                Workout = "Treino C",
                Exercise = "Esteira",
                Type = "Cardio",
                Sets = (int?)null,
                Reps = "",
                Rest = (int?)null,
                Duration = (decimal?)20,
                Distance = (decimal?)2.5m,
                Speed = (decimal?)7.5m,
                Incline = (decimal?)2m,
                Order = 5
            }
        };

        var row = WorkoutSheetLayout.ExercisesFirstDataRow;

        foreach (var item in examples)
        {
            sheet.Cell(row, WorkoutSheetLayout.ExerciseWorkoutColumn)
                .SetValue(item.Workout);

            sheet.Cell(row, WorkoutSheetLayout.ExerciseNameColumn)
                .SetValue(item.Exercise);

            sheet.Cell(row, WorkoutSheetLayout.ExerciseTypeColumn)
                .SetValue(item.Type);

            if (item.Sets.HasValue)
                sheet.Cell(row, WorkoutSheetLayout.TargetSetsColumn)
                    .SetValue(item.Sets.Value);

            sheet.Cell(row, WorkoutSheetLayout.TargetRepsColumn)
                .SetValue(item.Reps);

            if (item.Rest.HasValue)
                sheet.Cell(row, WorkoutSheetLayout.RestSecondsColumn)
                    .SetValue(item.Rest.Value);

            if (item.Duration.HasValue)
                sheet.Cell(row, WorkoutSheetLayout.TargetDurationColumn)
                    .SetValue(item.Duration.Value);

            if (item.Distance.HasValue)
                sheet.Cell(row, WorkoutSheetLayout.TargetDistanceColumn)
                    .SetValue(item.Distance.Value);

            if (item.Speed.HasValue)
                sheet.Cell(row, WorkoutSheetLayout.TargetSpeedColumn)
                    .SetValue(item.Speed.Value);

            if (item.Incline.HasValue)
                sheet.Cell(row, WorkoutSheetLayout.TargetInclineColumn)
                    .SetValue(item.Incline.Value);

            sheet.Cell(row, WorkoutSheetLayout.SortOrderColumn)
                .SetValue(item.Order);

            row++;
        }

        // Largura das colunas
        sheet.Column(1).Width = 18;
        sheet.Column(2).Width = 38;
        sheet.Column(3).Width = 16;
        sheet.Column(4).Width = 12;
        sheet.Column(5).Width = 16;
        sheet.Column(6).Width = 22;
        sheet.Column(7).Width = 20;
        sheet.Column(8).Width = 18;
        sheet.Column(9).Width = 20;
        sheet.Column(10).Width = 16;
        sheet.Column(11).Width = 12;

        // Alinhamento numérico
        sheet.Columns(4, 11)
            .Style.Alignment.Horizontal =
                XLAlignmentHorizontalValues.Center;

        sheet.SheetView.FreezeRows(
            WorkoutSheetLayout.ExercisesHeaderRow);
    }

    // ---------------------------------------------------------------
    // Estilo dos cabeçalhos
    // ---------------------------------------------------------------
    private static void StyleHeader(IXLRange header)
    {
        header.Style.Font.Bold = true;
        header.Style.Font.FontColor = XLColor.White;
        header.Style.Fill.BackgroundColor = HeaderColor;
        header.Style.Alignment.Vertical =
            XLAlignmentVerticalValues.Center;

        header.Style.Alignment.Horizontal =
            XLAlignmentHorizontalValues.Center;
    }
}
