using System.Collections;
using System.Text.Json;
using Avro.File;
using Avro.File.Snappy;
using Avro.Generic;
using MURIC.Application.Interfaces;

namespace MURIC.Infrastructure.Avro;

/// <summary>
/// Lee un archivo .avro (incluyendo compresión Snappy) y lo convierte a JSON legible con indentación.
/// </summary>
public sealed class MuricAvroFileReader : IAvroFileReader
{
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        WriteIndented = true
    };

    public Task<string> ReadAsPrettyJsonAsync(string avroPath, CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();

        if (!File.Exists(avroPath))
            throw new FileNotFoundException($"No se encontró el archivo AVRO en: {avroPath}", avroPath);

        var records = new List<object?>();

        using var reader = DataFileReader<GenericRecord>.OpenReader(avroPath);
        while (reader.HasNext())
        {
            cancellationToken.ThrowIfCancellationRequested();
            var record = reader.Next();
            records.Add(ConvertAvroValue(record));
        }

        var payload = records.Count == 1 ? records[0] : records;
        var json = JsonSerializer.Serialize(payload, JsonOptions);
        return Task.FromResult(json);
    }

    private static object? ConvertAvroValue(object? value)
    {
        if (value is null)
            return null;

        if (value is GenericRecord record)
        {
            var dict = new Dictionary<string, object?>(StringComparer.Ordinal);
            foreach (var field in record.Schema.Fields)
            {
                dict[field.Name] = ConvertAvroValue(record[field.Name]);
            }
            return dict;
        }

        if (value is GenericEnum enumValue)
            return enumValue.Value;

        if (value is DateTime dt)
            return dt.ToString("yyyy-MM-dd");

        if (value is byte[] bytes)
            return Convert.ToBase64String(bytes);

        if (value is IEnumerable enumerable and not string)
        {
            var list = new List<object?>();
            foreach (var item in enumerable)
                list.Add(ConvertAvroValue(item));
            return list;
        }

        return value;
    }
}
