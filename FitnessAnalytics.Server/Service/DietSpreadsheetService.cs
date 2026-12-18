using ClosedXML.Excel;
using FitnessAnalytics.Server.Spreadsheets;
using FitnessAnalytics.Server.Dtos.Diet;
namespace FitnessAnalytics.Server.Services;
using FitnessAnalytics.Server.Dtos.DietImport;
using System.Globalization;
public class DietSpreadsheetService : IDietSpreadsheetService
{
    // Verde do app (emerald-500) no cabeçalho das tabelas
    private static readonly XLColor HeaderColor = XLColor.FromHtml("#10B981");

    public byte[] BuildTemplate()
    {
        using var workbook = new XLWorkbook();

        // A ordem de criação é a ordem das abas
        BuildInstructionsSheet(workbook);
        BuildDietSheet(workbook);
        BuildMealsSheet(workbook);

        using var stream = new MemoryStream();
        workbook.SaveAs(stream);
        return stream.ToArray();
    }
    public byte[] ExportDiet(DietResponse diet)
    {
        using var workbook = new XLWorkbook();

        // Mantém as mesmas três abas do modelo.
        BuildInstructionsSheet(workbook);
        BuildExportDietSheet(workbook, diet);
        BuildExportMealsSheet(workbook, diet);

        using var stream = new MemoryStream();

        workbook.SaveAs(stream);

        return stream.ToArray();
    }
    public DietImportPreviewResponse PreviewImport(Stream file, CancellationToken ct = default)
    {
        var result = new DietImportPreviewResponse();

        using var workbook = ImportWorkbook.Open(file, ct);
        ct.ThrowIfCancellationRequested();

        // Verifica se as abas obrigatórias existem.
        if (!workbook.Worksheets.TryGetWorksheet(
                DietSheetLayout.DietSheet, out var dietSheet))
        {
            result.Errors.Add(new DietImportError
            {
                Row = 0,
                Column = "Aba Dieta",
                Message = "A planilha não possui a aba Dieta."
            });
        }

        if (!workbook.Worksheets.TryGetWorksheet(
                DietSheetLayout.MealsSheet, out var mealsSheet))
        {
            result.Errors.Add(new DietImportError
            {
                Row = 0,
                Column = "Aba Refeições",
                Message = "A planilha não possui a aba Refeições."
            });
        }

        if (result.Errors.Count > 0)
        {
            result.IsValid = false;
            return result;
        }

        ReadDietData(dietSheet!, result);

        ReadMealsData(mealsSheet!, result, ct);

        result.IsValid = result.Errors.Count == 0;

        return result;
    }
    private static void ReadDietData(
    IXLWorksheet sheet,
    DietImportPreviewResponse result)
    {
        var goal = sheet.Cell(DietSheetLayout.GoalRow, 2)
            .GetString().Trim();

        var caloriesCell = sheet.Cell(DietSheetLayout.CaloriesRow, 2);

        var proteinCell = sheet.Cell(DietSheetLayout.ProteinRow, 2);

        // Objetivo
        if (string.IsNullOrWhiteSpace(goal))
        {
            result.Errors.Add(new DietImportError
            {
                Row = DietSheetLayout.GoalRow,
                Column = "Objetivo",
                Message = "O objetivo da dieta é obrigatório."
            });
        }
        else if (goal.Length > DietSheetLayout.GoalMaxLength)
        {
            result.Errors.Add(new DietImportError
            {
                Row = DietSheetLayout.GoalRow,
                Column = "Objetivo",
                Message = $"O objetivo deve ter no máximo {DietSheetLayout.GoalMaxLength} caracteres."
            });
        }
        else
        {
            result.Goal = goal;
        }

        // Calorias
        if (!int.TryParse(caloriesCell.GetString(), out var calories)
            || calories <= 0)
        {
            result.Errors.Add(new DietImportError
            {
                Row = DietSheetLayout.CaloriesRow,
                Column = "Calorias diárias",
                Message = "Informe uma quantidade válida de calorias."
            });
        }
        else
        {
            result.DailyCalories = calories;
        }

        // Proteína (campo opcional)
        if (!proteinCell.IsEmpty())
        {
            if (!int.TryParse(proteinCell.GetString(), out var protein)
                || protein <= 0)
            {
                result.Errors.Add(new DietImportError
                {
                    Row = DietSheetLayout.ProteinRow,
                    Column = "Meta de proteína",
                    Message = "Informe uma quantidade válida de proteína."
                });
            }
            else
            {
                result.ProteinGoalG = protein;
            }
        }
    }
    private static void ReadMealsData(IXLWorksheet sheet, DietImportPreviewResponse result, CancellationToken ct)
    {
        var lastRow = sheet.LastRowUsed()?.RowNumber()
                      ?? DietSheetLayout.MealsHeaderRow;

        DietImportMealPreview? currentMeal = null;

        for (var row = DietSheetLayout.MealsFirstDataRow;
             row <= lastRow;
             row++)
        {
            ct.ThrowIfCancellationRequested();
            var name = sheet.Cell(row, DietSheetLayout.MealColumn)
                .GetString().Trim();

            var timeCell = sheet.Cell(row, DietSheetLayout.TimeColumn);

            var food = sheet.Cell(row, DietSheetLayout.FoodColumn)
                .GetString().Trim();

            // Ignora linhas completamente vazias.
            if (string.IsNullOrWhiteSpace(name)
                && timeCell.IsEmpty()
                && string.IsNullOrWhiteSpace(food))
            {
                continue;
            }

            var rowHasError = false;

            // Validação do nome da refeição.
            if (string.IsNullOrWhiteSpace(name))
            {
                result.Errors.Add(new DietImportError
                {
                    Row = row,
                    Column = "Refeição",
                    Message = "O nome da refeição é obrigatório."
                });

                rowHasError = true;
            }
            else if (name.Length > DietSheetLayout.MealNameMaxLength)
            {
                result.Errors.Add(new DietImportError
                {
                    Row = row,
                    Column = "Refeição",
                    Message = $"O nome deve ter no máximo {DietSheetLayout.MealNameMaxLength} caracteres."
                });

                rowHasError = true;
            }

            // Validação do horário.
            if (!TryReadTime(timeCell, out var time))
            {
                result.Errors.Add(new DietImportError
                {
                    Row = row,
                    Column = "Horário",
                    Message = "Horário inválido. Utilize HH:mm."
                });

                rowHasError = true;
            }

            // Validação do alimento.
            if (food.Length > DietSheetLayout.FoodMaxLength)
            {
                result.Errors.Add(new DietImportError
                {
                    Row = row,
                    Column = "Alimento",
                    Message = $"O alimento deve ter no máximo {DietSheetLayout.FoodMaxLength} caracteres."
                });

                rowHasError = true;
            }

            if (rowHasError)
                continue;

            var formattedTime = time.ToString("HH:mm");

            // Verifica se a linha pertence à refeição anterior.
            if (currentMeal == null
                || currentMeal.Name != name
                || currentMeal.Time != formattedTime)
            {
                currentMeal = new DietImportMealPreview
                {
                    Name = name,
                    Time = formattedTime
                };

                result.Meals.Add(currentMeal);
            }

            if (!string.IsNullOrWhiteSpace(food))
            {
                currentMeal.Foods.Add(food);
            }
        }

        if (result.Meals.Count == 0)
        {
            result.Errors.Add(new DietImportError
            {
                Row = DietSheetLayout.MealsFirstDataRow,
                Column = "Refeições",
                Message = "A planilha precisa possuir pelo menos uma refeição."
            });
        }
    }
    private static bool TryReadTime(
    IXLCell cell,
    out TimeOnly time)
    {
        time = default;

        if (cell.TryGetValue<TimeSpan>(out var timeSpan)
            && timeSpan >= TimeSpan.Zero
            && timeSpan < TimeSpan.FromDays(1))
        {
            time = TimeOnly.FromTimeSpan(timeSpan);
            return true;
        }

        var value = cell.GetFormattedString().Trim();

        var formats = new[]
        {
        "HH:mm",
        "H:mm",
        "HH:mm:ss",
        "H:mm:ss"
    };

        return TimeOnly.TryParseExact(
            value,
            formats,
            CultureInfo.InvariantCulture,
            DateTimeStyles.None,
            out time);
    }
    // ---------------------------------------------------------------
    // Aba "Dieta": dados reais da dieta
    // ---------------------------------------------------------------
    private static void BuildExportDietSheet(
        XLWorkbook workbook,
        DietResponse diet)
    {
        var sheet = workbook.Worksheets.Add(
            DietSheetLayout.DietSheet
        );

        sheet.Cell(DietSheetLayout.DietHeaderRow, 1)
            .SetValue("Campo");

        sheet.Cell(DietSheetLayout.DietHeaderRow, 2)
            .SetValue("Valor");

        sheet.Cell(DietSheetLayout.GoalRow, 1)
            .SetValue(DietSheetLayout.GoalLabel);

        sheet.Cell(DietSheetLayout.GoalRow, 2)
            .SetValue(diet.Goal);

        sheet.Cell(DietSheetLayout.CaloriesRow, 1)
            .SetValue(DietSheetLayout.CaloriesLabel);

        sheet.Cell(DietSheetLayout.CaloriesRow, 2)
            .SetValue(diet.DailyCalories);

        sheet.Cell(DietSheetLayout.ProteinRow, 1)
            .SetValue(DietSheetLayout.ProteinLabel);

        if (diet.ProteinGoalG is int proteinGoal && proteinGoal > 0)
        {
            sheet.Cell(DietSheetLayout.ProteinRow, 2)
                .SetValue(proteinGoal);
        }

        StyleHeader(
            sheet.Range(
                DietSheetLayout.DietHeaderRow,
                1,
                DietSheetLayout.DietHeaderRow,
                2
            )
        );

        sheet.Range(
            DietSheetLayout.GoalRow,
            1,
            DietSheetLayout.ProteinRow,
            1
        ).Style.Font.Bold = true;

        sheet.Column(1).Width = 28;
        sheet.Column(2).Width = 24;
    }

    // ---------------------------------------------------------------
    // Aba "Refeições": dados reais das refeições e alimentos
    // ---------------------------------------------------------------
    private static void BuildExportMealsSheet(
        XLWorkbook workbook,
        DietResponse diet)
    {
        var sheet = workbook.Worksheets.Add(
            DietSheetLayout.MealsSheet
        );

        sheet.Cell(DietSheetLayout.MealsHeaderRow,
            DietSheetLayout.MealColumn)
            .SetValue(DietSheetLayout.MealHeader);

        sheet.Cell(DietSheetLayout.MealsHeaderRow,
            DietSheetLayout.TimeColumn)
            .SetValue(DietSheetLayout.TimeHeader);

        sheet.Cell(DietSheetLayout.MealsHeaderRow,
            DietSheetLayout.FoodColumn)
            .SetValue(DietSheetLayout.FoodHeader);

        StyleHeader(
            sheet.Range(
                DietSheetLayout.MealsHeaderRow,
                1,
                DietSheetLayout.MealsHeaderRow,
                3
            )
        );

        var row = DietSheetLayout.MealsFirstDataRow;

        foreach (var meal in diet.Meals)
        {
            // O horário vem formatado como HH:mm pelo DietService.
            var time = TimeOnly.ParseExact(meal.Time, "HH:mm");

            // Se a refeição não possuir alimentos,
            // ainda assim exportamos seu nome e horário.
            if (meal.Foods.Count == 0)
            {
                sheet.Cell(row, DietSheetLayout.MealColumn)
                    .SetValue(meal.Name);

                sheet.Cell(row, DietSheetLayout.TimeColumn)
                    .SetValue(time.ToTimeSpan());

                row++;
                continue;
            }

            foreach (var food in meal.Foods)
            {
                sheet.Cell(row, DietSheetLayout.MealColumn)
                    .SetValue(meal.Name);

                sheet.Cell(row, DietSheetLayout.TimeColumn)
                    .SetValue(time.ToTimeSpan());

                sheet.Cell(row, DietSheetLayout.FoodColumn)
                    .SetValue(food.Description);

                row++;
            }
        }

        sheet.Column(DietSheetLayout.TimeColumn)
            .Style.DateFormat.Format = DietSheetLayout.TimeFormat;

        sheet.Column(DietSheetLayout.MealColumn).Width = 24;
        sheet.Column(DietSheetLayout.TimeColumn).Width = 12;
        sheet.Column(DietSheetLayout.FoodColumn).Width = 44;

        sheet.SheetView.FreezeRows(
            DietSheetLayout.MealsHeaderRow
        );
    }


    // ---------------------------------------------------------------
    // Aba "Instruções"
    // ---------------------------------------------------------------
    private static void BuildInstructionsSheet(XLWorkbook workbook)
    {
        var sheet = workbook.Worksheets.Add(DietSheetLayout.InstructionsSheet);

        var lines = new[]
        {
            "Como preencher o modelo de dieta",
            "",
            $"1. Aba \"{DietSheetLayout.DietSheet}\": informe o objetivo, as calorias diárias e a meta de proteína. " +
                "Calorias e proteína devem ser números inteiros.",
            $"2. Aba \"{DietSheetLayout.MealsSheet}\": escreva uma linha para cada alimento. " +
                "Repita o nome e o horário da refeição em todas as linhas dela.",
            "3. O horário deve estar no formato HH:mm (exemplo: 07:00).",
            "4. A ordem das refeições e dos alimentos é a ordem em que aparecem na planilha.",
            $"5. Limites de tamanho: nome da refeição até {DietSheetLayout.MealNameMaxLength} caracteres " +
                $"e alimento até {DietSheetLayout.FoodMaxLength} caracteres.",
            "6. As linhas de exemplo mostram o formato. Apague ou substitua todas pelas suas.",
            "7. Ao enviar a planilha, você verá uma prévia com os possíveis erros antes de salvar. " +
                "A dieta atual será arquivada, e não apagada."
        };

        for (var i = 0; i < lines.Length; i++)
        {
            sheet.Cell(i + 1, 1).SetValue(lines[i]);
        }

        sheet.Cell(1, 1).Style.Font.Bold = true;
        sheet.Cell(1, 1).Style.Font.FontSize = 14;

        sheet.Column(1).Width = 100;
        sheet.Column(1).Style.Alignment.WrapText = true;
    }

    // ---------------------------------------------------------------
    // Aba "Dieta": objetivo, calorias e proteína
    // ---------------------------------------------------------------
    private static void BuildDietSheet(XLWorkbook workbook)
    {
        var sheet = workbook.Worksheets.Add(DietSheetLayout.DietSheet);

        sheet.Cell(DietSheetLayout.DietHeaderRow, 1).SetValue("Campo");
        sheet.Cell(DietSheetLayout.DietHeaderRow, 2).SetValue("Valor");

        sheet.Cell(DietSheetLayout.GoalRow, 1).SetValue(DietSheetLayout.GoalLabel);
        sheet.Cell(DietSheetLayout.GoalRow, 2).SetValue("Hipertrofia");

        sheet.Cell(DietSheetLayout.CaloriesRow, 1).SetValue(DietSheetLayout.CaloriesLabel);
        sheet.Cell(DietSheetLayout.CaloriesRow, 2).SetValue(2800);

        sheet.Cell(DietSheetLayout.ProteinRow, 1).SetValue(DietSheetLayout.ProteinLabel);
        sheet.Cell(DietSheetLayout.ProteinRow, 2).SetValue(180);

        StyleHeader(sheet.Range(DietSheetLayout.DietHeaderRow, 1, DietSheetLayout.DietHeaderRow, 2));

        // Os rótulos da coluna A não devem ser editados
        sheet.Range(DietSheetLayout.GoalRow, 1, DietSheetLayout.ProteinRow, 1).Style.Font.Bold = true;

        sheet.Column(1).Width = 28;
        sheet.Column(2).Width = 24;
        sheet.Range(DietSheetLayout.GoalRow, 2, DietSheetLayout.ProteinRow, 2)
            .Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Left;
    }

    // ---------------------------------------------------------------
    // Aba "Refeições": uma linha por alimento
    // ---------------------------------------------------------------
    private static void BuildMealsSheet(XLWorkbook workbook)
    {
        var sheet = workbook.Worksheets.Add(DietSheetLayout.MealsSheet);

        sheet.Cell(DietSheetLayout.MealsHeaderRow, DietSheetLayout.MealColumn)
            .SetValue(DietSheetLayout.MealHeader);
        sheet.Cell(DietSheetLayout.MealsHeaderRow, DietSheetLayout.TimeColumn)
            .SetValue(DietSheetLayout.TimeHeader);
        sheet.Cell(DietSheetLayout.MealsHeaderRow, DietSheetLayout.FoodColumn)
            .SetValue(DietSheetLayout.FoodHeader);

        StyleHeader(sheet.Range(DietSheetLayout.MealsHeaderRow, 1, DietSheetLayout.MealsHeaderRow, 3));

        // Exemplo: mesma dieta do usuário demo
        var example = new (string Meal, int Hour, int Minute, string Food)[]
        {
            ("Café da manhã",   7,  0, "3 ovos mexidos"),
            ("Café da manhã",   7,  0, "2 fatias de pão integral"),
            ("Café da manhã",   7,  0, "1 banana"),
            ("Café da manhã",   7,  0, "200ml de leite"),
            ("Lanche da manhã", 10, 0, "1 iogurte natural"),
            ("Lanche da manhã", 10, 0, "30g de castanhas"),
            ("Almoço",          12, 30, "150g de frango grelhado"),
            ("Almoço",          12, 30, "150g de arroz"),
            ("Almoço",          12, 30, "100g de feijão"),
            ("Almoço",          12, 30, "Salada à vontade"),
            ("Lanche da tarde", 16, 0, "30g de whey protein"),
            ("Lanche da tarde", 16, 0, "1 banana"),
            ("Lanche da tarde", 16, 0, "40g de aveia"),
            ("Jantar",          20, 0, "150g de carne magra"),
            ("Jantar",          20, 0, "200g de batata-doce"),
            ("Jantar",          20, 0, "Legumes")
        };

        var row = DietSheetLayout.MealsFirstDataRow;

        foreach (var item in example)
        {
            sheet.Cell(row, DietSheetLayout.MealColumn).SetValue(item.Meal);
            sheet.Cell(row, DietSheetLayout.TimeColumn).SetValue(new TimeSpan(item.Hour, item.Minute, 0));
            sheet.Cell(row, DietSheetLayout.FoodColumn).SetValue(item.Food);
            row++;
        }

        // Horário como hora de verdade no Excel, exibida como 07:00
        sheet.Column(DietSheetLayout.TimeColumn).Style.DateFormat.Format = DietSheetLayout.TimeFormat;
        sheet.Column(DietSheetLayout.TimeColumn).Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Left;

        sheet.Column(DietSheetLayout.MealColumn).Width = 24;
        sheet.Column(DietSheetLayout.TimeColumn).Width = 12;
        sheet.Column(DietSheetLayout.FoodColumn).Width = 44;

        // Cabeçalho fixo ao rolar a planilha
        sheet.SheetView.FreezeRows(DietSheetLayout.MealsHeaderRow);
    }

    // ---------------------------------------------------------------
    // Estilo
    // ---------------------------------------------------------------
    private static void StyleHeader(IXLRange header)
    {
        header.Style.Font.Bold = true;
        header.Style.Font.FontColor = XLColor.White;
        header.Style.Fill.BackgroundColor = HeaderColor;
        PdfImport.ConfigurePrintLayout(header.Worksheet);
    }
}
