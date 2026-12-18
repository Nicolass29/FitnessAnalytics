using System.Globalization;
using System.IO.Compression;
using System.Xml;
using ClosedXML.Excel;

namespace FitnessAnalytics.Server.Spreadsheets;

internal static class ImportWorkbook
{
    internal const int MaxDataRows = 1_000;
    private const int MaxRowsWithHeader = MaxDataRows + 1;
    private const int MaxCells = 25_000;
    private const int MaxParts = 128;
    private const int MaxExpandedBytes = 20 * 1024 * 1024;

    public static XLWorkbook Open(Stream input, CancellationToken ct)
    {
        ct.ThrowIfCancellationRequested();
        try
        {
            CheckPackage(input, ct);
            input.Position = 0;
            ct.ThrowIfCancellationRequested();
            return new XLWorkbook(input);
        }
        catch (Exception ex) when (ex is not (InvalidDataException or OperationCanceledException or OutOfMemoryException))
        {
            throw new InvalidDataException("Não foi possível ler a planilha. Confira o arquivo e use o modelo do aplicativo.", ex);
        }
    }

    // Valida o pacote antes que o ClosedXML materialize as abas, inclusive as ocultas.
    private static void CheckPackage(Stream input, CancellationToken ct)
    {
        using var archive = new ZipArchive(input, ZipArchiveMode.Read, leaveOpen: true);
        if (archive.Entries.Count > MaxParts)
            throw new InvalidDataException("A planilha contém muitos arquivos internos. Use o modelo do aplicativo.");

        var remaining = MaxExpandedBytes;
        foreach (var part in archive.Entries)
        {
            if (part.Length > remaining)
                throw new InvalidDataException("A planilha descompactada pode ter até 20 MB.");
            remaining -= (int)part.Length;
        }

        var cells = 0;
        Span<byte> buffer = stackalloc byte[16 * 1024];
        foreach (var part in archive.Entries)
        {
            ct.ThrowIfCancellationRequested();
            // Confere os tamanhos reais sem guardar imagens e outros anexos na memória.
            using var source = part.Open();
            var isXml = part.FullName.EndsWith(".xml", StringComparison.OrdinalIgnoreCase);
            using var content = isXml ? new MemoryStream((int)part.Length) : null;
            var bytesRead = 0;
            int count;
            while ((count = source.Read(buffer)) > 0)
            {
                ct.ThrowIfCancellationRequested();
                bytesRead += count;
                if (bytesRead > part.Length)
                    throw new InvalidDataException("O tamanho descompactado da planilha é inválido.");

                content?.Write(buffer[..count]);
            }

            if (bytesRead != part.Length)
                throw new InvalidDataException("A planilha está incompleta. Salve o arquivo novamente.");

            if (content is null) continue;
            content.Position = 0;
            CheckWorksheet(content, ref cells, ct);
        }
    }

    private static void CheckWorksheet(Stream xml, ref int cells, CancellationToken ct)
    {
        using var reader = XmlReader.Create(xml, new XmlReaderSettings
        {
            DtdProcessing = DtdProcessing.Prohibit,
            XmlResolver = null,
            MaxCharactersInDocument = MaxExpandedBytes
        });
        reader.MoveToContent();
        if (reader.LocalName != "worksheet") return;

        var rows = 0;
        while (reader.Read())
        {
            ct.ThrowIfCancellationRequested();
            if (reader.NodeType != XmlNodeType.Element) continue;

            switch (reader.LocalName)
            {
                case "row":
                    rows++;
                    if (rows > MaxRowsWithHeader) throw TooManyRows();
                    if (reader.GetAttribute("r") is string row) CheckRowNumber(row);
                    break;
                case "c":
                    if (++cells > MaxCells)
                        throw new InvalidDataException("A planilha pode conter até 25.000 células no total.");

                    // Uma única célula distante também pode ampliar o intervalo percorrido.
                    if (reader.GetAttribute("r") is string address)
                    {
                        var reference = address.AsSpan();
                        var start = reference.IndexOfAnyInRange('0', '9');
                        if (start <= 0) throw new InvalidDataException("Referência de célula inválida na planilha.");
                        CheckRowNumber(reference[start..]);
                    }
                    break;
            }
        }
    }

    private static void CheckRowNumber(ReadOnlySpan<char> value)
    {
        if (!int.TryParse(value, NumberStyles.None, CultureInfo.InvariantCulture, out var row) || row < 1)
            throw new InvalidDataException("Número de linha inválido na planilha.");
        if (row > MaxRowsWithHeader) throw TooManyRows();
    }

    private static InvalidDataException TooManyRows() =>
        new("Cada aba pode ter até 1.000 linhas de dados, além do cabeçalho.");
}
