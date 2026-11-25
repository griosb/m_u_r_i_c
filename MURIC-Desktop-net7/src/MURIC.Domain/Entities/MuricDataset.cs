namespace MURIC.Domain.Entities;

/// <summary>Conjunto consolidado con los arreglos oficiales MURIC y metadatos de la entidad.</summary>
public sealed class MuricDataset
{
    public EntityConfiguration? Entity { get; init; }
    public required IReadOnlyList<IDictionary<string, object?>> Credits { get; init; }
    public required IReadOnlyList<IDictionary<string, object?>> Attributes { get; init; }
    public required IReadOnlyList<IDictionary<string, object?>> Movements { get; init; }
}
