using MURIC.Application.Interfaces;
using MURIC.Domain.Entities;

namespace MURIC.Application.UseCases;

public sealed record MuricAvroGenerationResult(
    string AvroFilePath,
    int CreditsCount,
    int AttributesCount,
    int MovementsCount);

public sealed class GenerateMuricAvroFromDatabase
{
    private readonly IMuricDatabaseService _databaseService;
    private readonly IAvroFileWriter _avroWriter;

    public GenerateMuricAvroFromDatabase(
        IMuricDatabaseService databaseService,
        IAvroFileWriter avroWriter)
    {
        _databaseService = databaseService;
        _avroWriter = avroWriter;
    }

    public async Task<MuricAvroGenerationResult> ExecuteAsync(
        DatabaseConnectionSettings dbSettings,
        EntityConfiguration entity,
        string outputFilePath,
        string? numRadic = null,
        CancellationToken cancellationToken = default)
    {
        var dataset = await _databaseService.ExecuteMuricReportAsync(
            dbSettings,
            entity,
            numRadic,
            cancellationToken);

        if (dataset.Credits.Count == 0)
            throw new InvalidOperationException(
                $"El procedimiento almacenado [dbo].[SPRPT_MURIC] no retornó registros para el período {entity.ReportingPeriod:MM/yyyy}.");

        var avroPath = outputFilePath.EndsWith(".avro", StringComparison.OrdinalIgnoreCase)
            ? outputFilePath
            : Path.Combine(outputFilePath, entity.BuildBaseFileName() + ".avro");

        var directory = Path.GetDirectoryName(avroPath);
        if (!string.IsNullOrEmpty(directory))
            Directory.CreateDirectory(directory);

        await _avroWriter.WriteAsync(dataset, avroPath, cancellationToken);

        return new MuricAvroGenerationResult(
            avroPath,
            dataset.Credits.Count,
            dataset.Attributes.Count,
            dataset.Movements.Count);
    }
}
