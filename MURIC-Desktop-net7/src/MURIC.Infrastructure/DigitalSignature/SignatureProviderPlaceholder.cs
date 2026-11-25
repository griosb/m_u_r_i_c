using MURIC.Application.Interfaces;
namespace MURIC.Infrastructure.DigitalSignature;

/// <summary>No simula una firma. Se implementará al conocer proveedor, certificado y formato exigido.</summary>
public sealed class SignatureProviderPlaceholder : IFileSigner
{
    public Task SignAsync(string inputPath, string outputPath, CancellationToken cancellationToken)
        => throw new NotSupportedException(
            "Firma digital pendiente: configure el proveedor autorizado y el certificado PKCS#7 del representante legal.");
}
