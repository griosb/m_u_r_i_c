using MURIC.Domain.Entities;
namespace MURIC.Application.Interfaces;

public interface IAvroFileWriter
{
    Task WriteAsync(MuricDataset dataset, string outputPath, CancellationToken cancellationToken);
}
