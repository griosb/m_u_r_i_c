namespace MURIC.Domain.Entities;

public sealed class DatabaseConnectionSettings
{
    public required string Server { get; init; }
    public required string Database { get; init; }
    public required string Username { get; init; }
    public required string Password { get; init; }
    public bool TrustServerCertificate { get; init; } = true;
}
