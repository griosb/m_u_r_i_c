using MURIC.Domain.Entities;
namespace MURIC.Application.Interfaces;

public interface IMuricValidator
{
    Task<IReadOnlyList<string>> ValidateAsync(MuricDataset dataset, CancellationToken cancellationToken);
}
