using System.Data;
using System.Globalization;
using Microsoft.Data.SqlClient;
using MURIC.Application.Interfaces;
using MURIC.Domain.Entities;

namespace MURIC.Infrastructure.DataSources;

/// <summary>
/// Conecta a SQL Server con usuario y contraseña, ejecuta [dbo].[SPRPT_MURIC]
/// y transforma el resultado en las tres colecciones del esquema oficial MURIC_V_2.0.12.
/// </summary>
public sealed class SqlServerMuricService : IMuricDatabaseService
{
    public static string BuildConnectionString(DatabaseConnectionSettings settings)
    {
        var builder = new SqlConnectionStringBuilder
        {
            DataSource = settings.Server.Trim(),
            InitialCatalog = settings.Database.Trim(),
            UserID = settings.Username.Trim(),
            Password = settings.Password,
            IntegratedSecurity = false,
            TrustServerCertificate = settings.TrustServerCertificate,
            Encrypt = false,
            ConnectTimeout = 15
        };

        return builder.ConnectionString;
    }

    public async Task TestConnectionAsync(DatabaseConnectionSettings settings, CancellationToken cancellationToken = default)
    {
        await using var connection = new SqlConnection(BuildConnectionString(settings));
        await connection.OpenAsync(cancellationToken);

        await using var command = connection.CreateCommand();
        command.CommandText = "SELECT 1";
        await command.ExecuteScalarAsync(cancellationToken);
    }

    public async Task<MuricDataset> ExecuteMuricReportAsync(
        DatabaseConnectionSettings settings,
        EntityConfiguration entity,
        string? numRadic = null,
        CancellationToken cancellationToken = default)
    {
        var credits = new List<IDictionary<string, object?>>();
        var attributes = new List<IDictionary<string, object?>>();
        var movements = new List<IDictionary<string, object?>>();

        await using var connection = new SqlConnection(BuildConnectionString(settings));
        await connection.OpenAsync(cancellationToken);

        await using var command = connection.CreateCommand();
        command.CommandType = CommandType.StoredProcedure;
        command.CommandText = "[dbo].[SPRPT_MURIC]";
        command.CommandTimeout = 300;

        command.Parameters.Add(new SqlParameter("@MES", SqlDbType.SmallInt) { Value = (short)entity.ReportingPeriod.Month });
        command.Parameters.Add(new SqlParameter("@ANIO", SqlDbType.Int) { Value = entity.ReportingPeriod.Year });

        var trimmedRadic = string.IsNullOrWhiteSpace(numRadic) ? null : numRadic.Trim();
        if (trimmedRadic is not null)
        {
            command.Parameters.Add(new SqlParameter("@I_NUM_RADIC", SqlDbType.VarChar, 20) { Value = trimmedRadic });
        }

        await using var reader = await command.ExecuteReaderAsync(cancellationToken);

        while (await reader.ReadAsync(cancellationToken))
        {
            var raw = new Dictionary<string, object?>(StringComparer.OrdinalIgnoreCase);
            for (var i = 0; i < reader.FieldCount; i++)
            {
                raw[reader.GetName(i)] = await reader.IsDBNullAsync(i, cancellationToken)
                    ? null
                    : reader.GetValue(i);
            }

            var contrato = GetString(raw, "CONTRATO", "SIN_CONTRATO");
            var cedula = GetString(raw, "CEDULA", "0");
            var nombre = GetString(raw, "NOMBRE", string.Empty);
            var tipoId = InferTipoIdentificacion(nombre, cedula);
            var tipoCredito = GetString(raw, "TIPO_CREDITO", string.Empty);
            var tipoVis = GetString(raw, "TIPO_VIS", string.Empty);

            credits.Add(new Dictionary<string, object?>(StringComparer.OrdinalIgnoreCase)
            {
                ["identificacion_credito_entidad"] = contrato,
                ["identificacion_negocio_vehiculo_universalidad"] = null,
                ["tipo_identificacion"] = tipoId,
                ["numero_identificacion"] = cedula,
                ["modalidad"] = MapModalidad(tipoCredito),
                ["codigo_producto"] = MapCodigoProducto(GetString(raw, "CODIGO_PRODUCTO", string.Empty), tipoCredito, tipoVis),
                ["calidad_deudor"] = "_1",
                ["fecha_desembolso"] = GetDate(raw, "FECHA_INICIO_CREDITO") ?? entity.ReportingPeriod.ToDateTime(TimeOnly.MinValue),
                ["fecha_vencimiento"] = GetDate(raw, "FECHA_FIN_CREDITO"),
                ["valor_desembolsado"] = GetDouble(raw, "VALOR_DESEMBOLSO") ?? 0.0,
                ["frecuencia_pago_capital"] = "_4",
                ["frecuencia_pago_intereses"] = "_4",
                ["tipo_tasa"] = "FS",
                ["tipo_garantia"] = "_1",
                ["moneda"] = "COP",
                ["marco_legal"] = "N000001"
            });

            AddAttributeIfPresent(attributes, contrato, tipoId, cedula, "_1", GetString(raw, "SEXO", string.Empty));
            AddAttributeIfPresent(attributes, contrato, tipoId, cedula, "_2", GetString(raw, "COD_MUNICIPIO", string.Empty));
            AddAttributeIfPresent(attributes, contrato, tipoId, cedula, "_3", tipoVis);
            AddAttributeIfPresent(attributes, contrato, tipoId, cedula, "_4", GetString(raw, "SCORING", string.Empty));
            AddAttributeIfPresent(attributes, contrato, tipoId, cedula, "_5", GetString(raw, "ENTIDAD_EJECUTORA", string.Empty));

            var estado = GetString(raw, "ESTADO_DEL_CREDITO", "NORMAL");
            var diasMora = Math.Max(0, GetInt(raw, "DIAS_MORA") ?? 0);
            var calificacion = NormalizeCalificacion(GetString(raw, "CATEGORIA_RIESGO", "A"));

            movements.Add(new Dictionary<string, object?>(StringComparer.OrdinalIgnoreCase)
            {
                ["identificacion_credito_entidad"] = contrato,
                ["tipo_identificacion"] = tipoId,
                ["numero_identificacion"] = cedula,
                ["calificacion_credito"] = calificacion,
                ["estado"] = estado.Equals("NORMAL", StringComparison.OrdinalIgnoreCase) ? "_1" : "_2",
                ["periodo_gracia"] = "_1",
                ["dias_mora"] = diasMora,
                ["tasa_interes"] = GetDouble(raw, "TASA_EA") ?? GetDouble(raw, "TASA"),
                ["spread_tasa_interes"] = 0.0,
                ["saldo_capital"] = GetDouble(raw, "CAPITAL_ML") ?? 0.0,
                ["saldo_intereses"] = GetDouble(raw, "INTERES_ML") ?? 0.0,
                ["saldo_otros"] = GetDouble(raw, "OTROS_CONCEPTOS") ?? 0.0,
                ["modelo_provisiones"] = "_1",
                ["provision_prociclica"] = GetDouble(raw, "PROVISION") ?? 0.0,
                ["provision_contraciclica"] = 0.0,
                ["provision_adicional_politica_entidad"] = 0.0,
                ["provision_otros"] = 0.0,
                ["cuota_esperada_capital"] = GetDouble(raw, "CUOTA_ESPERADA_CAPITAL_ML"),
                ["cuota_esperada_intereses"] = GetDouble(raw, "CUOTA_ESPERADA_INTERES_ML"),
                ["pago_recibido_capital"] = GetDouble(raw, "CUOTA_RECIBIDA_CAPITAL_ML"),
                ["pago_recibido_intereses"] = GetDouble(raw, "CUOTA_RECIBIDA_INTERES_ML"),
                ["valor_garantia"] = GetDouble(raw, "VALOR_GARANTIA"),
                ["fecha_garantia"] = GetDate(raw, "FECHA_ULTIMO_AVALUO"),
                ["probabilidad_incumplimiento_credito"] = null,
                ["perdida_dado_incumplimiento"] = null
            });
        }

        return new MuricDataset
        {
            Entity = entity,
            Credits = credits,
            Attributes = attributes,
            Movements = movements
        };
    }

    private static void AddAttributeIfPresent(
        List<IDictionary<string, object?>> list,
        string contrato,
        string tipoId,
        string cedula,
        string clave,
        string valor)
    {
        if (string.IsNullOrWhiteSpace(valor)) return;

        list.Add(new Dictionary<string, object?>(StringComparer.OrdinalIgnoreCase)
        {
            ["identificacion_credito_entidad"] = contrato,
            ["tipo_identificacion"] = tipoId,
            ["numero_identificacion"] = cedula,
            ["clave_atributo"] = clave,
            ["valor_atributo"] = valor.Trim()
        });
    }

    private static string InferTipoIdentificacion(string nombre, string cedula)
    {
        if (nombre.Contains("S.A.S", StringComparison.OrdinalIgnoreCase)
            || nombre.Contains("S.A.", StringComparison.OrdinalIgnoreCase)
            || nombre.Contains("LTDA", StringComparison.OrdinalIgnoreCase)
            || nombre.Contains("EMPRESA", StringComparison.OrdinalIgnoreCase)
            || (cedula.Length == 9 && cedula.StartsWith("9", StringComparison.Ordinal)))
        {
            return "_3"; // NIT
        }

        return "_1"; // Cédula de ciudadanía
    }

    private static string MapModalidad(string tipoCredito)
    {
        if (tipoCredito.Contains("COMERCIAL", StringComparison.OrdinalIgnoreCase)) return "_1";
        if (tipoCredito.Contains("CONSUMO", StringComparison.OrdinalIgnoreCase)) return "_2";
        if (tipoCredito.Contains("VIVIENDA", StringComparison.OrdinalIgnoreCase)) return "_3";
        if (tipoCredito.Contains("MICRO", StringComparison.OrdinalIgnoreCase)) return "_4";
        return "_3";
    }

    private static string MapCodigoProducto(string rawCode, string tipoCredito, string tipoVis)
    {
        if (!string.IsNullOrWhiteSpace(rawCode))
        {
            var normalized = rawCode.StartsWith('_') ? rawCode : "_" + rawCode;
            return normalized;
        }

        if (tipoCredito.Contains("COMERCIAL", StringComparison.OrdinalIgnoreCase)) return "_101";
        if (tipoCredito.Contains("CONSUMO", StringComparison.OrdinalIgnoreCase)) return "_201";
        if (tipoCredito.Contains("MICRO", StringComparison.OrdinalIgnoreCase)) return "_401";
        if (tipoVis.Equals("VIS", StringComparison.OrdinalIgnoreCase)) return "_301";
        return "_302";
    }

    private static string NormalizeCalificacion(string raw)
    {
        var upper = raw.Trim().ToUpperInvariant();
        return upper is "A" or "B" or "C" or "D" or "E" ? upper : "A";
    }

    private static string GetString(IDictionary<string, object?> row, string key, string fallback)
    {
        if (!row.TryGetValue(key, out var val) || val is null || val is DBNull)
            return fallback;
        var text = Convert.ToString(val, CultureInfo.InvariantCulture)?.Trim();
        return string.IsNullOrEmpty(text) ? fallback : text;
    }

    private static int? GetInt(IDictionary<string, object?> row, string key)
    {
        if (!row.TryGetValue(key, out var val) || val is null || val is DBNull)
            return null;
        if (val is int i) return i;
        var text = Convert.ToString(val, CultureInfo.InvariantCulture)?.Trim();
        if (string.IsNullOrEmpty(text)) return null;
        return int.TryParse(text, NumberStyles.Any, CultureInfo.InvariantCulture, out var parsed)
            ? parsed
            : decimal.TryParse(text, NumberStyles.Any, CultureInfo.InvariantCulture, out var dec)
                ? (int)dec
                : null;
    }

    private static double? GetDouble(IDictionary<string, object?> row, string key)
    {
        if (!row.TryGetValue(key, out var val) || val is null || val is DBNull)
            return null;
        if (val is double d) return double.IsNaN(d) || double.IsInfinity(d) ? null : d;
        if (val is decimal dec) return (double)dec;
        var text = Convert.ToString(val, CultureInfo.InvariantCulture)?.Trim();
        if (string.IsNullOrEmpty(text)) return null;
        return double.TryParse(text, NumberStyles.Any, CultureInfo.InvariantCulture, out var parsed) && !double.IsNaN(parsed) && !double.IsInfinity(parsed)
            ? parsed
            : null;
    }

    private static DateTime? GetDate(IDictionary<string, object?> row, string key)
    {
        if (!row.TryGetValue(key, out var val) || val is null || val is DBNull)
            return null;
        if (val is DateTime dt) return dt.Date;
        if (val is DateOnly d) return d.ToDateTime(TimeOnly.MinValue);
        if (DateTime.TryParse(Convert.ToString(val, CultureInfo.InvariantCulture), CultureInfo.InvariantCulture, DateTimeStyles.None, out var parsed))
            return parsed.Date;
        return null;
    }
}
