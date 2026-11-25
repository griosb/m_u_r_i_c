namespace MURIC.Domain.Entities;

public sealed class EntityConfiguration
{
    public required string EntityTypeCode { get; init; }
    public required string EntityCode { get; init; }
    public required DateOnly ReportingPeriod { get; init; }

    public string BuildBaseFileName() => $"T{EntityTypeCode}_C{EntityCode}_muric_{ReportingPeriod:ddMMyyyy}";
}
