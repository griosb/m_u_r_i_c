using System.Globalization;
using Avro;
using Avro.File;
using Avro.File.Snappy;
using Avro.Generic;
using MURIC.Application.Interfaces;
using MURIC.Domain.Entities;

namespace MURIC.Infrastructure.Avro;

/// <summary>
/// Escribe el archivo binario AVRO conforme al esquema oficial MURIC_V_2.0.12.json
/// utilizando compresión Snappy (sin cifrado ni firma PKCS#7 en esta etapa).
/// </summary>
public sealed class MuricAvroFileWriter : IAvroFileWriter
{
    private readonly string _schemaPath;

    public MuricAvroFileWriter(string? schemaPath = null)
    {
        _schemaPath = schemaPath
            ?? Path.Combine(AppContext.BaseDirectory, "schemas", "MURIC_V_2.0.12.json");
    }

    public Task WriteAsync(MuricDataset dataset, string outputPath, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();

        if (!File.Exists(_schemaPath))
            throw new FileNotFoundException($"No se encontró el esquema oficial AVRO en: {_schemaPath}", _schemaPath);

        var schemaJson = File.ReadAllText(_schemaPath);
        var rootSchema = (RecordSchema)Schema.Parse(schemaJson);

        var entity = dataset.Entity
            ?? throw new InvalidOperationException("Faltan los metadatos de la entidad (EntityConfiguration) para construir el registro raíz MURIC.");

        if (!int.TryParse(entity.EntityTypeCode, NumberStyles.Integer, CultureInfo.InvariantCulture, out var tipoEntidad))
            throw new InvalidOperationException($"El tipo de entidad '{entity.EntityTypeCode}' debe ser numérico entero.");

        if (!int.TryParse(entity.EntityCode, NumberStyles.Integer, CultureInfo.InvariantCulture, out var codigoEntidad))
            throw new InvalidOperationException($"El código de entidad '{entity.EntityCode}' debe ser numérico entero.");

        var rootRecord = new GenericRecord(rootSchema);
        rootRecord.Add("tipo_entidad", tipoEntidad);
        rootRecord.Add("codigo_entidad", codigoEntidad);
        rootRecord.Add("fecha_corte", entity.ReportingPeriod.ToDateTime(TimeOnly.MinValue, DateTimeKind.Utc));

        rootRecord.Add("creditos", BuildRecordArray(rootSchema, "creditos", dataset.Credits));
        rootRecord.Add("demograficos", BuildRecordArray(rootSchema, "demograficos", dataset.Attributes));
        rootRecord.Add("movimientos", BuildRecordArray(rootSchema, "movimientos", dataset.Movements));

        var directory = Path.GetDirectoryName(outputPath);
        if (!string.IsNullOrEmpty(directory))
            Directory.CreateDirectory(directory);

        var datumWriter = new GenericDatumWriter<GenericRecord>(rootSchema);
        using var fileStream = File.Create(outputPath);
        using var dataFileWriter = DataFileWriter<GenericRecord>.OpenWriter(datumWriter, fileStream, new SnappyCodec());
        dataFileWriter.Append(rootRecord);

        return Task.CompletedTask;
    }

    private static GenericRecord[] BuildRecordArray(
        RecordSchema rootSchema,
        string arrayFieldName,
        IReadOnlyList<IDictionary<string, object?>> rows)
    {
        var arraySchema = (ArraySchema)rootSchema[arrayFieldName].Schema;
        var itemSchema = (RecordSchema)arraySchema.ItemSchema;
        var result = new GenericRecord[rows.Count];

        for (var i = 0; i < rows.Count; i++)
        {
            var row = rows[i];
            var record = new GenericRecord(itemSchema);

            foreach (var field in itemSchema.Fields)
            {
                row.TryGetValue(field.Name, out var rawValue);
                var converted = ConvertValue(rawValue, field.Schema, field.Name);
                record.Add(field.Name, converted);
            }

            result[i] = record;
        }

        return result;
    }

    private static object? ConvertValue(object? rawValue, Schema schema, string fieldName)
    {
        if (schema is UnionSchema unionSchema)
        {
            if (rawValue is null || rawValue is DBNull)
                return null;

            var nonNullSchema = unionSchema.Schemas.FirstOrDefault(s => s.Tag != Schema.Type.Null)
                ?? throw new InvalidOperationException($"Unión sin tipo no-nulo en el campo '{fieldName}'.");

            if (rawValue is string s && string.IsNullOrWhiteSpace(s) && nonNullSchema.Tag != Schema.Type.String)
                return null;

            return ConvertValue(rawValue, nonNullSchema, fieldName);
        }

        if (rawValue is null || rawValue is DBNull)
        {
            return DefaultValueForNonNullSchema(schema);
        }

        if (schema is LogicalSchema logicalSchema)
        {
            if (logicalSchema.LogicalTypeName == "date")
            {
                return rawValue switch
                {
                    DateTime dt => DateTime.SpecifyKind(dt.Date, DateTimeKind.Utc),
                    DateOnly d => d.ToDateTime(TimeOnly.MinValue, DateTimeKind.Utc),
                    string s when DateTime.TryParse(s, CultureInfo.InvariantCulture, DateTimeStyles.None, out var parsed)
                        => DateTime.SpecifyKind(parsed.Date, DateTimeKind.Utc),
                    _ => DateTime.UtcNow.Date
                };
            }
        }

        if (schema is EnumSchema enumSchema)
        {
            var symbol = Convert.ToString(rawValue, CultureInfo.InvariantCulture)?.Trim();
            if (string.IsNullOrEmpty(symbol) || !enumSchema.Contains(symbol))
                symbol = enumSchema.Symbols.First();

            return new GenericEnum(enumSchema, symbol);
        }

        return schema.Tag switch
        {
            Schema.Type.String => Convert.ToString(rawValue, CultureInfo.InvariantCulture) ?? string.Empty,
            Schema.Type.Int => Convert.ToInt32(rawValue, CultureInfo.InvariantCulture),
            Schema.Type.Long => Convert.ToInt64(rawValue, CultureInfo.InvariantCulture),
            Schema.Type.Double => Convert.ToDouble(rawValue, CultureInfo.InvariantCulture),
            Schema.Type.Float => Convert.ToSingle(rawValue, CultureInfo.InvariantCulture),
            Schema.Type.Boolean => Convert.ToBoolean(rawValue, CultureInfo.InvariantCulture),
            _ => rawValue
        };
    }

    private static object DefaultValueForNonNullSchema(Schema schema)
    {
        if (schema is LogicalSchema { LogicalTypeName: "date" })
            return DateTime.UtcNow.Date;

        if (schema is EnumSchema enumSchema)
            return new GenericEnum(enumSchema, enumSchema.Symbols.First());

        return schema.Tag switch
        {
            Schema.Type.String => string.Empty,
            Schema.Type.Int => 0,
            Schema.Type.Long => 0L,
            Schema.Type.Double => 0.0,
            Schema.Type.Float => 0f,
            Schema.Type.Boolean => false,
            _ => string.Empty
        };
    }
}
