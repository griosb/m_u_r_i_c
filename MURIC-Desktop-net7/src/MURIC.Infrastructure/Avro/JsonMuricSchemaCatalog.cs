using System.Text.Json;
using MURIC.Application.Interfaces;

namespace MURIC.Infrastructure.Avro;

/// <summary>Reads the official Avro JSON schema without modifying its field order or symbols.</summary>
public sealed class JsonMuricSchemaCatalog : IMuricSchemaCatalog
{
    public async Task<MuricSchemaSummary> LoadSummaryAsync(string schemaPath, CancellationToken cancellationToken = default)
    {
        await using var stream = File.OpenRead(schemaPath);
        using var document = await JsonDocument.ParseAsync(stream, cancellationToken: cancellationToken);
        var root = document.RootElement;
        var rootFields = ReadFields(root.GetProperty("fields"));
        var sections = new List<MuricSchemaSection>();

        foreach (var field in root.GetProperty("fields").EnumerateArray())
        {
            if (field.GetProperty("type").ValueKind != JsonValueKind.Object) continue;
            var type = field.GetProperty("type");
            if (!type.TryGetProperty("type", out var typeName) || typeName.GetString() != "array") continue;
            var item = type.GetProperty("items");
            sections.Add(new MuricSchemaSection(
                field.GetProperty("name").GetString()!,
                item.GetProperty("name").GetString()!,
                ReadFields(item.GetProperty("fields"))));
        }

        return new MuricSchemaSummary(root.GetProperty("name").GetString()!, rootFields, sections);
    }

    private static IReadOnlyList<MuricSchemaField> ReadFields(JsonElement fields) => fields.EnumerateArray().Select(field =>
    {
        var type = field.GetProperty("type");
        var nullable = type.ValueKind == JsonValueKind.Array && type.EnumerateArray().Any(x => x.ValueKind == JsonValueKind.String && x.GetString() == "null");
        var actual = type.ValueKind == JsonValueKind.Array
            ? type.EnumerateArray().FirstOrDefault(x => !(x.ValueKind == JsonValueKind.String && x.GetString() == "null"))
            : type;
        var typeLabel = DescribeType(actual);
        var symbols = new List<string>();
        if (actual.ValueKind == JsonValueKind.Object && actual.TryGetProperty("symbols", out var symbolArray))
            symbols.AddRange(symbolArray.EnumerateArray().Select(x => x.GetString() ?? string.Empty));
        return new MuricSchemaField(field.GetProperty("name").GetString()!, typeLabel, nullable, symbols);
    }).ToArray();

    private static string DescribeType(JsonElement type)
    {
        if (type.ValueKind == JsonValueKind.String) return type.GetString() ?? "unknown";
        if (type.ValueKind != JsonValueKind.Object) return "unknown";
        if (type.TryGetProperty("logicalType", out var logical)) return $"{type.GetProperty("type").GetString()} ({logical.GetString()})";
        return type.TryGetProperty("name", out var name) ? $"enum {name.GetString()}" : type.GetProperty("type").GetString() ?? "unknown";
    }
}
