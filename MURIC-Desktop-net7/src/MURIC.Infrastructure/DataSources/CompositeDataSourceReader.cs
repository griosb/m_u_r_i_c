using MURIC.Application.Interfaces;
namespace MURIC.Infrastructure.DataSources;

/// <summary>Enruta CSV/XLSX a lector tabular y archivos .json de configuración a ADO.NET.</summary>
public sealed class CompositeDataSourceReader : IDataSourceReader
{
    private readonly TabularFileReader _files = new();
    private readonly DatabaseSourceReader _database = new();

    public Task<IReadOnlyList<IDictionary<string, object?>>> ReadAsync(string source, CancellationToken cancellationToken)
        => Path.GetExtension(source).Equals(".json", StringComparison.OrdinalIgnoreCase)
            ? _database.ReadAsync(source, cancellationToken)
            : _files.ReadAsync(source, cancellationToken);
}
