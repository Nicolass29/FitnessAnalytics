using System.Text;
using System.Globalization;
using ClosedXML.Excel;
using UglyToad.PdfPig;
using UglyToad.PdfPig.AcroForms.Fields;
using UglyToad.PdfPig.Content;

namespace FitnessAnalytics.Server.Spreadsheets;

internal enum ImportDocument
{
    Evaluations,
    Diet,
    Workouts
}

internal static class PdfImport
{
    private const int MaxPages = 30;
    private const int MaxWordsPerPage = 8_000;
    private const int MaxRowsPerTable = ImportWorkbook.MaxDataRows;

    private sealed record Table(string Sheet, string[] Headers, string[]? RowLabels = null);

    private static readonly Table Evaluations = new(EvaluationSpreadsheet.SheetName, EvaluationSpreadsheet.Headers);
    private static readonly Table Diet = new(DietSheetLayout.DietSheet, ["Campo", "Valor"],
        [DietSheetLayout.GoalLabel, DietSheetLayout.CaloriesLabel, DietSheetLayout.ProteinLabel]);
    private static readonly Table Meals = new(DietSheetLayout.MealsSheet,
        [DietSheetLayout.MealHeader, DietSheetLayout.TimeHeader, DietSheetLayout.FoodHeader]);
    private static readonly Table Workouts = new(WorkoutSheetLayout.WorkoutsSheet,
        [WorkoutSheetLayout.WorkoutNameHeader, WorkoutSheetLayout.FocusHeader]);
    private static readonly Table Exercises = new(WorkoutSheetLayout.ExercisesSheet, WorkoutSheetLayout.ExerciseHeaders);

    public static bool IsSupported(string fileName) =>
        IsPdf(fileName) || Path.GetExtension(fileName).Equals(".xlsx", StringComparison.OrdinalIgnoreCase);

    public static void ConfigurePrintLayout(IXLWorksheet sheet)
    {
        sheet.PageSetup.PageOrientation = XLPageOrientation.Landscape;
        sheet.PageSetup.FitToPages(1, 0);
        sheet.PageSetup.SetRowsToRepeatAtTop(1, 1);
    }

    private static bool IsPdf(string fileName) =>
        Path.GetExtension(fileName).Equals(".pdf", StringComparison.OrdinalIgnoreCase);

    // A representação intermediária permite aplicar as mesmas regras de prévia e gravação aos dois formatos.
    public static Stream Open(IFormFile file, ImportDocument kind, CancellationToken ct)
    {
        ct.ThrowIfCancellationRequested();
        if (!IsPdf(file.FileName))
            return file.OpenReadStream();

        try
        {
            using var source = file.OpenReadStream();
            Span<byte> signature = stackalloc byte[5];
            if (source.ReadAtLeast(signature, signature.Length, throwOnEndOfStream: false) != signature.Length
                || !signature.SequenceEqual("%PDF-"u8))
            {
                throw new InvalidDataException("O arquivo enviado não é um PDF válido.");
            }
            source.Position = 0;

            using var document = PdfDocument.Open(source);
            using var workbook = new XLWorkbook();
            ReadDocument(document, workbook, kind, ct);

            var output = new MemoryStream();
            try
            {
                ct.ThrowIfCancellationRequested();
                workbook.SaveAs(output);
                ct.ThrowIfCancellationRequested();
                output.Position = 0;
                return output;
            }
            catch
            {
                output.Dispose();
                throw;
            }
        }
        catch (Exception ex) when (ex is not (InvalidDataException or OperationCanceledException or OutOfMemoryException))
        {
            throw new InvalidDataException("Não foi possível ler o PDF. Use um arquivo com texto selecionável e sem senha.", ex);
        }
    }

    private static void ReadDocument(PdfDocument document, XLWorkbook workbook, ImportDocument kind, CancellationToken ct)
    {
        if (document.NumberOfPages > MaxPages)
            throw new InvalidDataException($"O PDF pode conter até {MaxPages} páginas.");

        Table[] tables = kind switch
        {
            ImportDocument.Evaluations => [Evaluations],
            ImportDocument.Diet => [Diet, Meals],
            ImportDocument.Workouts => [Workouts, Exercises],
            _ => throw new ArgumentOutOfRangeException(nameof(kind))
        };
        if (TryReadTemplate(document, workbook, kind, tables, ct))
            return;

        var rowCounts = new Dictionary<Table, int>();
        var summaryRows = new HashSet<int>();

        foreach (var page in document.GetPages())
        {
            ct.ThrowIfCancellationRequested();
            Table? current = null;
            double[] boundaries = [];
            var foundHeader = false;

            foreach (var line in ReadLines(page))
            {
                ct.ThrowIfCancellationRequested();
                var isHeader = false;
                foreach (var table in tables)
                {
                    var positions = FindColumns(line, table.Headers);
                    if (positions is null && table == Evaluations)
                        positions = FindColumns(line, table.Headers[..EvaluationSpreadsheet.RequiredHeaderCount]);
                    if (positions is null)
                        continue;

                    current = table;
                    boundaries = positions;
                    isHeader = true;
                    break;
                }

                if (current is null)
                    continue;

                if (isHeader)
                {
                    foundHeader = true;
                    if (rowCounts.TryAdd(current, 0))
                        WriteRow(workbook.AddWorksheet(current.Sheet), 1, current.Headers);
                    continue;
                }

                var cells = ReadCells(line, boundaries);
                var count = ++rowCounts[current];
                if (count > MaxRowsPerTable)
                    throw new InvalidDataException($"A tabela {current.Sheet} pode conter até {MaxRowsPerTable} linhas.");

                var row = count + 1;
                if (current.RowLabels is not null)
                {
                    var index = Array.FindIndex(current.RowLabels, label => Normalize(label) == Normalize(cells[0]));
                    row = index + 2;
                    if (index < 0 || !summaryRows.Add(row))
                        throw new InvalidDataException("Confira os campos de objetivo, calorias e proteína no PDF da dieta.");
                }
                WriteRow(workbook.Worksheet(current.Sheet), row, cells);
            }

            if (!foundHeader)
            {
                throw new InvalidDataException(
                    $"Não foi encontrada uma tabela na página {page.Number}. Use texto selecionável e repita os cabeçalhos em cada página.");
            }
        }

        foreach (var table in tables)
        {
            if (!rowCounts.ContainsKey(table))
                throw new InvalidDataException($"O PDF deve conter a tabela {table.Sheet} com os cabeçalhos do modelo.");
        }
    }

    private static bool TryReadTemplate(PdfDocument document, XLWorkbook workbook, ImportDocument kind,
        Table[] tables, CancellationToken ct)
    {
        if (!document.TryGetForm(out var form))
            return false;

        const string templatePrefix = "ritmado_";
        var fields = form.Fields.OfType<AcroTextField>()
            .Where(field => field.Information.PartialName?.StartsWith(templatePrefix, StringComparison.Ordinal) == true)
            .Take(1_001)
            .ToArray();
        if (fields.Length == 0)
            return false;

        if (fields.Length > 1_000)
            throw new InvalidDataException("O PDF contém campos demais para importar.");

        var sheets = tables.Select(table =>
        {
            var sheet = workbook.AddWorksheet(table.Sheet);
            WriteRow(sheet, 1, table.Headers);
            return sheet;
        }).ToArray();
        var kindName = kind.ToString().ToLowerInvariant();
        var positions = new HashSet<(int Table, int Row, int Column)>();
        foreach (var field in fields)
        {
            ct.ThrowIfCancellationRequested();
            var parts = field.Information.PartialName!.Split('_', 6);
            if (parts.Length != 5 || parts[1] != kindName
                || !int.TryParse(parts[2], NumberStyles.None, CultureInfo.InvariantCulture, out var table)
                || table >= tables.Length
                || !int.TryParse(parts[3], NumberStyles.None, CultureInfo.InvariantCulture, out var row)
                || row < 2 || row > MaxRowsPerTable + 1
                || !int.TryParse(parts[4], NumberStyles.None, CultureInfo.InvariantCulture, out var column)
                || column < 1 || column > tables[table].Headers.Length
                || (tables[table].RowLabels is { } labels && (column != 2 || row > labels.Length + 1))
                || !positions.Add((table, row, column)))
            {
                throw new InvalidDataException("Envie o modelo PDF desta tela, preenchido e salvo com os campos editáveis.");
            }

            var value = field.Value?.Trim();
            if (!string.IsNullOrEmpty(value))
                sheets[table].Cell(row, column).SetValue(value);
        }

        return true;
    }

    private static IEnumerable<Word[]> ReadLines(Page page)
    {
        var words = page.GetWords().Take(MaxWordsPerPage + 1).ToArray();
        if (words.Length > MaxWordsPerPage)
            throw new InvalidDataException($"A página {page.Number} contém texto demais para importar.");

        var line = new List<Word>();
        var baseline = double.PositiveInfinity;
        var tolerance = 0d;
        foreach (var word in words.OrderByDescending(word => word.BoundingBox.Bottom))
        {
            var bottom = word.BoundingBox.Bottom;
            if (baseline - bottom > tolerance)
            {
                if (line.Count > 0)
                    yield return line.OrderBy(word => word.BoundingBox.Left).ToArray();

                line.Clear();
                baseline = bottom;
                tolerance = Math.Clamp(word.BoundingBox.Height / 3, 0.75, 2.5);
            }
            line.Add(word);
        }

        if (line.Count > 0)
            yield return line.OrderBy(word => word.BoundingBox.Left).ToArray();
    }

    private static double[]? FindColumns(Word[] line, string[] headers)
    {
        var boundaries = new double[headers.Length];
        var word = 0;
        for (var column = 0; column < headers.Length; column++)
        {
            while (word < line.Length && Normalize(line[word].Text).Length == 0)
                word++;

            if (word == line.Length)
                return null;

            boundaries[column] = line[word].BoundingBox.Left - 1.5;
            var expected = Normalize(headers[column]);
            var actual = string.Empty;
            while (word < line.Length && actual.Length < expected.Length)
            {
                actual += Normalize(line[word++].Text);
                if (!expected.StartsWith(actual, StringComparison.Ordinal))
                    return null;
            }

            if (actual != expected)
                return null;
        }

        return line.Skip(word).All(remainder => Normalize(remainder.Text).Length == 0) ? boundaries : null;
    }

    private static string[] ReadCells(Word[] line, double[] boundaries)
    {
        var cells = new string[boundaries.Length];
        Array.Fill(cells, string.Empty);
        var column = 0;
        foreach (var word in line)
        {
            while (column + 1 < boundaries.Length && word.BoundingBox.Left >= boundaries[column + 1])
                column++;

            cells[column] = cells[column].Length == 0 ? word.Text : $"{cells[column]} {word.Text}";
        }
        return cells;
    }

    private static void WriteRow(IXLWorksheet sheet, int row, string[] values)
    {
        for (var index = 0; index < values.Length; index++)
        {
            if (values[index].Length > 0)
                sheet.Cell(row, index + 1).SetValue(values[index]);
        }
    }

    private static string Normalize(string text) =>
        string.Concat(text.Normalize(NormalizationForm.FormD).Where(char.IsLetterOrDigit)).ToUpperInvariant();
}
