using ClosedXML.Excel;
using FitnessAnalytics.Server.Dtos.Evaluations;
using System.ComponentModel.DataAnnotations;
using System.Globalization;

namespace FitnessAnalytics.Server.Spreadsheets;

internal static class EvaluationSpreadsheet
{
    internal const string SheetName = "Avaliações";
    private const int MaxRows = ImportWorkbook.MaxDataRows;
    private static readonly CultureInfo Brazilian = CultureInfo.GetCultureInfo("pt-BR");
    internal const int RequiredHeaderCount = 7;
    internal static readonly string[] Headers =
    [
        "Data", "Peso (kg)", "Gordura corporal (%)", "Massa muscular (kg)",
        "Cintura (cm)", "IMC", "Metabolismo basal (kcal)", "Idade (anos)"
    ];

    public static byte[] BuildTemplate()
    {
        using var workbook = new XLWorkbook();
        var sheet = workbook.Worksheets.Add(SheetName);
        for (var index = 0; index < Headers.Length; index++)
        {
            sheet.Cell(1, index + 1).Value = Headers[index];
        }

        var header = sheet.Range(1, 1, 1, Headers.Length);
        header.Style.Fill.BackgroundColor = XLColor.FromHtml("#10B981");
        header.Style.Font.Bold = true;
        sheet.SheetView.FreezeRows(1);
        sheet.Column(1).Style.DateFormat.Format = "dd/mm/yyyy";
        sheet.Columns(2, 6).Style.NumberFormat.Format = "0.00";
        sheet.Columns(7, 8).Style.NumberFormat.Format = "0";
        sheet.Columns(1, Headers.Length).AdjustToContents();
        sheet.Column(1).Width = 15;
        PdfImport.ConfigurePrintLayout(sheet);

        var instructions = workbook.Worksheets.Add("Instruções");
        instructions.Cell("A1").Value = "Como preencher o modelo";
        instructions.Cell("A1").Style.Font.Bold = true;
        instructions.Cell("A2").Value = "Use uma linha por avaliação na aba Avaliações e preserve os cabeçalhos.";
        instructions.Cell("A3").Value = "Data e peso são obrigatórios. Preencha a data no formato DD/MM/AAAA.";
        instructions.Cell("A4").Value = "Informe as medidas como números. Para 24,5% de gordura, digite 24,5.";
        instructions.Cell("A5").Value = "O metabolismo basal é opcional e deve ser um número inteiro em kcal.";
        instructions.Cell("A6").Value = "Com a altura cadastrada no perfil, o IMC pode ser calculado automaticamente.";
        instructions.Cell("A8").Value = "Se informar a idade, use os anos completos na data de cada avaliação.";
        instructions.Cell("A7").Value = "Salve como .xlsx e revise a planilha no app antes de confirmar a importação.";
        instructions.Column(1).AdjustToContents();

        using var stream = new MemoryStream();
        workbook.SaveAs(stream);
        return stream.ToArray();
    }

    public static EvaluationImportPreview Preview(Stream stream, CancellationToken ct)
    {
        using var workbook = ImportWorkbook.Open(stream, ct);
        ct.ThrowIfCancellationRequested();
        var result = new EvaluationImportPreview();
        if (!workbook.Worksheets.TryGetWorksheet(SheetName, out var sheet)
            || !Headers.Take(RequiredHeaderCount).Select((header, index) => header.Equals(
                sheet.Cell(1, index + 1).GetString().Trim(),
                StringComparison.OrdinalIgnoreCase)).All(matches => matches))
        {
            result.Errors.Add(new(0, "Use a aba e os cabeçalhos do modelo de avaliações."));
            return result;
        }

        var rows = sheet.RowsUsed().Where(row => row.RowNumber() > 1).Take(MaxRows + 1).ToList();
        if (rows.Count > MaxRows)
        {
            result.Errors.Add(new(0, $"A planilha pode conter até {MaxRows} linhas de avaliações."));
            return result;
        }

        var readsAge = Headers[7].Equals(sheet.Cell(1, 8).GetString().Trim(), StringComparison.OrdinalIgnoreCase);
        var dates = new HashSet<DateOnly>();
        foreach (var row in rows)
        {
            ct.ThrowIfCancellationRequested();
            var number = row.RowNumber();
            try
            {
                var metabolism = ReadNumber(row.Cell(7));
                if (metabolism is not null && metabolism != decimal.Truncate(metabolism.Value))
                {
                    throw new FormatException("O metabolismo basal deve ser um número inteiro.");
                }

                var evaluation = new SaveEvaluationRequest
                {
                    Date = ReadDate(row.Cell(1)),
                    WeightKg = ReadNumber(row.Cell(2)),
                    BodyFatPct = ReadNumber(row.Cell(3)),
                    MuscleMassKg = ReadNumber(row.Cell(4)),
                    WaistCm = ReadNumber(row.Cell(5)),
                    Bmi = ReadNumber(row.Cell(6)),
                    BasalMetabolism = (int?)metabolism
                };

                if (readsAge && ReadNumber(row.Cell(8)) is decimal age)
                {
                    if (age != decimal.Truncate(age))
                        throw new FormatException("A idade deve ser um número inteiro.");
                    evaluation.AgeYears = (int)age;
                }

                var errors = new List<ValidationResult>();
                if (!Validator.TryValidateObject(evaluation, new ValidationContext(evaluation), errors, true))
                {
                    result.Errors.AddRange(errors.Select(error => new EvaluationImportError(number, error.ErrorMessage!)));
                }
                else if (!dates.Add(evaluation.Date!.Value))
                {
                    result.Errors.Add(new(number, "Esta data está repetida na planilha."));
                }
                else
                {
                    result.Items.Add(new(number, evaluation));
                }
            }
            catch (FormatException ex)
            {
                result.Errors.Add(new(number, ex.Message));
            }
            catch (OverflowException)
            {
                result.Errors.Add(new(number, "A linha contém um número fora do intervalo aceito."));
            }
        }

        if (rows.Count == 0)
        {
            result.Errors.Add(new(0, "Preencha pelo menos uma avaliação na planilha."));
        }

        return result;
    }

    private static DateOnly? ReadDate(IXLCell cell)
    {
        if (cell.IsEmpty()) return null;
        if (cell.DataType == XLDataType.DateTime) return DateOnly.FromDateTime(cell.GetDateTime());
        if (DateOnly.TryParseExact(cell.GetString().Trim(), ["d/M/yyyy", "yyyy-MM-dd"],
                Brazilian, DateTimeStyles.None, out var date))
        {
            return date;
        }

        throw new FormatException("Informe a data no formato dia/mês/ano.");
    }

    private static decimal? ReadNumber(IXLCell cell)
    {
        if (cell.IsEmpty()) return null;
        if (cell.DataType == XLDataType.Number) return (decimal)cell.GetDouble();

        var value = cell.GetString().Trim();
        const NumberStyles styles = NumberStyles.AllowLeadingSign | NumberStyles.AllowDecimalPoint;
        if (decimal.TryParse(value, styles, Brazilian, out var number)
            || decimal.TryParse(value, styles, CultureInfo.InvariantCulture, out number))
        {
            return number;
        }

        throw new FormatException($"Informe um número na coluna {Headers[cell.Address.ColumnNumber - 1]}.");
    }
}
