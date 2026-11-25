namespace MURIC.Application.Interfaces;

public interface IMuricSchemaCatalog
{
    Task<MuricSchemaSummary> LoadSummaryAsync(string schemaPath, CancellationToken cancellationToken = default);
}

public sealed record MuricSchemaSummary(
    string Name,
    IReadOnlyList<MuricSchemaField> RootFields,
    IReadOnlyList<MuricSchemaSection> Sections);

public sealed record MuricSchemaSection(string Name, string RecordName, IReadOnlyList<MuricSchemaField> Fields);
public sealed record MuricSchemaField(string Name, string Type, bool Nullable, IReadOnlyList<string> EnumSymbols);
