using MURIC.Application.Interfaces;
using MURIC.Domain.Entities;

namespace MURIC.Application.UseCases;

public sealed class GenerateMuricPackage
{
    private readonly IDataSourceReader _reader;
    private readonly IMuricValidator _validator;
    private readonly IAvroFileWriter _avroWriter;
    private readonly IFileSigner _signer;

    public GenerateMuricPackage(
        IDataSourceReader reader,
        IMuricValidator validator,
        IAvroFileWriter avroWriter,
        IFileSigner signer)
    {
        _reader = reader;
        _validator = validator;
        _avroWriter = avroWriter;
        _signer = signer;
    }

    public async Task<string> ExecuteAsync(
        EntityConfiguration entity,
        string creditsSource,
        string attributesSource,
        string movementsSource,
        string outputDirectory,
        CancellationToken cancellationToken = default)
    {
        var dataset = new MuricDataset
        {
            Credits = await _reader.ReadAsync(creditsSource, cancellationToken),
            Attributes = await _reader.ReadAsync(attributesSource, cancellationToken),
            Movements = await _reader.ReadAsync(movementsSource, cancellationToken)
        };

        var errors = await _validator.ValidateAsync(dataset, cancellationToken);
        if (errors.Count > 0)
            throw new InvalidOperationException("Validación MURIC fallida:\n" + string.Join("\n", errors));

        Directory.CreateDirectory(outputDirectory);
        var baseName = entity.BuildBaseFileName();
        var avroPath = Path.Combine(outputDirectory, baseName + ".avro");
        var packagePath = Path.Combine(outputDirectory, baseName + ".avro.p7z");

        await _avroWriter.WriteAsync(dataset, avroPath, cancellationToken);
        await _signer.SignAsync(avroPath, packagePath, cancellationToken);
        return packagePath;
    }
}
