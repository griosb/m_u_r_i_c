namespace MURIC.Application.Interfaces;

/// <summary>Abstracción pendiente de seleccionar proveedor/certificado autorizado PKCS#7.</summary>
public interface IFileSigner
{
    Task SignAsync(string inputPath, string outputPath, CancellationToken cancellationToken);
}
