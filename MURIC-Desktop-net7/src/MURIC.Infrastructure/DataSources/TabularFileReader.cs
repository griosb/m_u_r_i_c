using System.Globalization;
using CsvHelper;
using ClosedXML.Excel;
using MURIC.Application.Interfaces;

namespace MURIC.Infrastructure.DataSources;

/// <summary>Lee CSV y Excel; devuelve filas flexibles para mapearlas al esquema MURIC oficial.</summary>
public sealed class TabularFileReader : IDataSourceReader
{
    public Task<IReadOnlyList<IDictionary<string, object?>>> ReadAsync(string source, CancellationToken cancellationToken)
    {
        var extension = Path.GetExtension(source).ToLowerInvariant();
        IReadOnlyList<IDictionary<string, object?>> rows = extension switch
        {
            ".csv" => ReadCsv(source),
            ".xlsx" or ".xlsm" => ReadExcel(source),
            _ => throw new NotSupportedException($"Formato no soportado: {extension}. Use CSV o XLSX.")
        };
        return Task.FromResult(rows);
    }

    private static IReadOnlyList<IDictionary<string, object?>> ReadCsv(string path)
    {
        using var reader = new StreamReader(path);
        using var csv = new CsvReader(reader, CultureInfo.InvariantCulture);
        using var records = csv.GetRecords<dynamic>().GetEnumerator();
        var result = new List<IDictionary<string, object?>>();
        while (records.MoveNext())
        {
            var row = (IDictionary<string, object?>)records.Current;
            result.Add(new Dictionary<string, object?>(row, StringComparer.OrdinalIgnoreCase));
        }
        return result;
    }

    private static IReadOnlyList<IDictionary<string, object?>> ReadExcel(string path)
    {
        using var workbook = new XLWorkbook(path);
        var sheet = workbook.Worksheets.First();
        var header = sheet.FirstRowUsed()?.CellsUsed().Select(c => c.GetString().Trim()).ToArray()
                     ?? Array.Empty<string>();
        if (header.Length == 0) return Array.Empty<IDictionary<string, object?>>();
        var result = new List<IDictionary<string, object?>>();
        foreach (var row in sheet.RowsUsed().Skip(1))
        {
            var item = new Dictionary<string, object?>(StringComparer.OrdinalIgnoreCase);
            for (var i = 0; i < header.Length; i++)
                item[header[i]] = row.Cell(i + 1).IsEmpty() ? null : row.Cell(i + 1).Value.ToString();
            result.Add(item);
        }
        return result;
    }
}
