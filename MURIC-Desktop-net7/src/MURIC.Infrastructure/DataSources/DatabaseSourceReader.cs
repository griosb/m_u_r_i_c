using System.Data.Common;
using System.Text.Json;
using MURIC.Application.Interfaces;

namespace MURIC.Infrastructure.DataSources;

/// <summary>
/// Lee una consulta parametrizada desde una conexión ADO.NET registrada en la máquina.
/// El campo source debe ser la ruta a un JSON con providerInvariantName, connectionString y query.
/// No guarda credenciales en código fuente.
/// </summary>
public sealed class DatabaseSourceReader
{
    public async Task<IReadOnlyList<IDictionary<string, object?>>> ReadAsync(string configPath, CancellationToken cancellationToken)
    {
        var options = JsonSerializer.Deserialize<DatabaseSourceOptions>(await File.ReadAllTextAsync(configPath, cancellationToken),
            new JsonSerializerOptions { PropertyNameCaseInsensitive = true })
            ?? throw new InvalidDataException("Configuración de base de datos vacía.");

        var factory = DbProviderFactories.GetFactory(options.ProviderInvariantName);
        await using var connection = factory.CreateConnection() ?? throw new InvalidOperationException("No fue posible crear la conexión ADO.NET.");
        connection.ConnectionString = options.ConnectionString;
        await connection.OpenAsync(cancellationToken);
        await using var command = connection.CreateCommand();
        command.CommandText = options.Query;
        await using var reader = await command.ExecuteReaderAsync(cancellationToken);
        var rows = new List<IDictionary<string, object?>>();
        while (await reader.ReadAsync(cancellationToken))
        {
            var row = new Dictionary<string, object?>(StringComparer.OrdinalIgnoreCase);
            for (var i = 0; i < reader.FieldCount; i++)
                row[reader.GetName(i)] = await reader.IsDBNullAsync(i, cancellationToken) ? null : reader.GetValue(i);
            rows.Add(row);
        }
        return rows;
    }

    private sealed class DatabaseSourceOptions
    {
        public string ProviderInvariantName { get; set; } = "";
        public string ConnectionString { get; set; } = "";
        public string Query { get; set; } = "";
    }
}
