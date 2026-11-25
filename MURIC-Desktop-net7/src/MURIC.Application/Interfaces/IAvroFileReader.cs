namespace MURIC.Application.Interfaces;

public interface IAvroFileReader
{
    Task<string> ReadAsPrettyJsonAsync(string avroPath, CancellationToken cancellationToken = default);
}
