using MURIC.Domain.Entities;
namespace MURIC.Application.Interfaces;

public interface IDataSourceReader
{
    Task<IReadOnlyList<IDictionary<string, object?>>> ReadAsync(string source, CancellationToken cancellationToken);
}
