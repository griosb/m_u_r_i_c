using MURIC.Application.Interfaces;
using MURIC.Domain.Entities;

namespace MURIC.Infrastructure.Avro;

/// <summary>
/// Bloqueo intencional: no escribir AVRO hasta incorporar el esquema oficial vigente MURIC.
/// Un AVRO genérico o inferido podría ser rechazado por la SFC.
/// </summary>
public sealed class AvroWriterPlaceholder : IAvroFileWriter
{
    public Task WriteAsync(MuricDataset dataset, string outputPath, CancellationToken cancellationToken)
        => throw new NotSupportedException(
            "Falta incorporar el esquema AVRO oficial MURIC vigente (créditos, atributos y movimientos). No se generó ningún archivo.");
}
