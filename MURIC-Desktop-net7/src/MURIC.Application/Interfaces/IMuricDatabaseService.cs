using MURIC.Domain.Entities;

namespace MURIC.Application.Interfaces;

public interface IMuricDatabaseService
{
    Task TestConnectionAsync(DatabaseConnectionSettings settings, CancellationToken cancellationToken = default);

    Task<MuricDataset> ExecuteMuricReportAsync(
        DatabaseConnectionSettings settings,
        EntityConfiguration entity,
        string? numRadic = null,
        CancellationToken cancellationToken = default);
}
