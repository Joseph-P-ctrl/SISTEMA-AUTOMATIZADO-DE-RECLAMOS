using Microsoft.Data.SqlClient;
using SistemaReclamos.DTOs;

namespace SistemaReclamos.Services;

public class NgcDataExtractionService : INgcDataExtractionService
{
    private readonly IConfiguration _configuration;

    public NgcDataExtractionService(IConfiguration configuration)
    {
        _configuration = configuration;
    }

    public async Task<NgcExtraccionResultadoDto> ExtraerLeidosYNoLeidosAsync(NgcLoginRequestDto request, CancellationToken cancellationToken = default)
    {
        var baseConnection = _configuration.GetConnectionString("ServidorNGC")
            ?? throw new InvalidOperationException("No existe ConnectionStrings:ServidorNGC en la configuración.");

        var builder = new SqlConnectionStringBuilder(baseConnection)
        {
            TrustServerCertificate = true
        };

        var hasUser = !string.IsNullOrWhiteSpace(request.Usuario);
        var hasPassword = !string.IsNullOrWhiteSpace(request.Contrasena);

        if (hasUser ^ hasPassword)
        {
            throw new ArgumentException("Si usará autenticación SQL, debe enviar usuario y contraseña.");
        }

        // Si se envían credenciales, se usa autenticación SQL. Si no, se respeta la autenticación integrada del appsettings.
        if (hasUser && hasPassword)
        {
            builder.IntegratedSecurity = false;
            builder.UserID = request.Usuario.Trim();
            builder.Password = request.Contrasena;
            builder.PersistSecurityInfo = false;
        }

        if (!string.IsNullOrWhiteSpace(request.Servidor))
        {
            builder.DataSource = request.Servidor.Trim();
        }

        if (!string.IsNullOrWhiteSpace(request.BaseDatos))
        {
            builder.InitialCatalog = request.BaseDatos.Trim();
        }

        var server = builder.DataSource;
        var database = builder.InitialCatalog;
        var limit = Math.Clamp(request.LimitePorGrupo <= 0 ? 1000 : request.LimitePorGrupo, 1, 10000);

        await using var connection = await OpenConnectionWithFallbackAsync(
            builder,
            hasUser,
            hasPassword,
            cancellationToken);

        var candidates = await DiscoverCandidatesAsync(connection, cancellationToken);
        if (candidates.Count == 0)
        {
            throw new InvalidOperationException("No se encontró una tabla con columna de estado leído/no leído en la base NGC.");
        }

        var best = candidates
            .OrderByDescending(x => x.Score)
            .First();

        var fullTable = $"[{best.SchemaName}].[{best.TableName}]";
        var estadoCol = $"[{best.EstadoColumn}]";
        var normalizedEstado = $"LOWER(LTRIM(RTRIM(CAST({estadoCol} AS NVARCHAR(120)))))";

        var whereNoLeido = $@"(
{estadoCol} IS NULL
OR {normalizedEstado} IN ('0','false','f','n','no','pendiente','nuevo','noleido','no leido','no leído')
)";

        var whereLeido = $@"(
{normalizedEstado} IN ('1','true','t','s','si','sí','leido','leído','atendido','procesado','cerrado','resuelto')
)";

        var totalNoLeidos = await ExecuteCountAsync(connection, fullTable, whereNoLeido, cancellationToken);
        var totalLeidos = await ExecuteCountAsync(connection, fullTable, whereLeido, cancellationToken);

        var noLeidos = await ExecuteRowsAsync(connection, fullTable, whereNoLeido, limit, cancellationToken);
        var leidos = await ExecuteRowsAsync(connection, fullTable, whereLeido, limit, cancellationToken);

        var response = new NgcExtraccionResultadoDto
        {
            Servidor = server,
            BaseDatos = database,
            TablaDetectada = fullTable,
            ColumnaEstado = best.EstadoColumn,
            TotalLeidos = totalLeidos,
            TotalNoLeidos = totalNoLeidos,
            Leidos = leidos,
            NoLeidos = noLeidos
        };

        if (!hasUser && !hasPassword)
        {
            response.Advertencias.Add("Conexión realizada usando autenticación integrada (Windows) de ConnectionStrings:ServidorNGC.");
        }

        if (totalLeidos > limit || totalNoLeidos > limit)
        {
            response.Advertencias.Add($"Se devolvieron hasta {limit} filas por grupo para visualización. Totales completos sí fueron calculados.");
        }

        response.Advertencias.Add($"Tabla detectada automáticamente: {fullTable} (columna estado: {best.EstadoColumn}).");
        return response;
    }

    private static async Task<SqlConnection> OpenConnectionWithFallbackAsync(
        SqlConnectionStringBuilder builder,
        bool hasUser,
        bool hasPassword,
        CancellationToken ct)
    {
        try
        {
            var connection = new SqlConnection(builder.ConnectionString);
            await connection.OpenAsync(ct);
            return connection;
        }
        catch (SqlException ex) when (ex.Number == 18456 && hasUser && hasPassword)
        {
            // Si las credenciales SQL fallan, intentamos con autenticación integrada.
            builder.IntegratedSecurity = true;
            builder.UserID = string.Empty;
            builder.Password = string.Empty;
            builder.PersistSecurityInfo = false;

            try
            {
                var fallbackConnection = new SqlConnection(builder.ConnectionString);
                await fallbackConnection.OpenAsync(ct);
                return fallbackConnection;
            }
            catch (SqlException ex2) when (ex2.Number == 18456)
            {
                throw new InvalidOperationException(
                    "No se pudo autenticar en SQL Server. Verifica permisos de tu usuario Windows en OptimusNGC o usa credenciales SQL válidas.",
                    ex2);
            }
                catch (SqlException exConn)
            {
                throw new InvalidOperationException(
                    $"No se pudo conectar al servidor SQL '{builder.DataSource}' (BD: '{builder.InitialCatalog}'). Verifica red/VPN, permisos y disponibilidad del servidor.",
                    exConn);
            }
        }
        catch (SqlException ex) when (ex.Number == 18456)
        {
            throw new InvalidOperationException(
                "No se pudo autenticar en SQL Server con autenticación integrada. Verifica que tu usuario Windows tenga acceso a OptimusNGC.",
                ex);
        }
        catch (SqlException ex)
        {
            throw new InvalidOperationException(
                $"No fue posible conectar con SQL Server ({builder.DataSource}/{builder.InitialCatalog}). Verifica red/VPN, disponibilidad del servidor y permisos de conexión.",
                ex);
        }
    }

    private static async Task<int> ExecuteCountAsync(SqlConnection connection, string fullTable, string whereClause, CancellationToken ct)
    {
        var sql = $"SELECT COUNT(1) FROM {fullTable} WITH (NOLOCK) WHERE {whereClause};";
        await using var cmd = new SqlCommand(sql, connection);
        var result = await cmd.ExecuteScalarAsync(ct);
        return result is null || result == DBNull.Value ? 0 : Convert.ToInt32(result);
    }

    private static async Task<List<Dictionary<string, object?>>> ExecuteRowsAsync(SqlConnection connection, string fullTable, string whereClause, int limit, CancellationToken ct)
    {
        var sql = $"SELECT TOP ({limit}) * FROM {fullTable} WITH (NOLOCK) WHERE {whereClause};";
        await using var cmd = new SqlCommand(sql, connection);
        await using var reader = await cmd.ExecuteReaderAsync(ct);

        var rows = new List<Dictionary<string, object?>>();
        while (await reader.ReadAsync(ct))
        {
            var row = new Dictionary<string, object?>(StringComparer.OrdinalIgnoreCase);
            for (var i = 0; i < reader.FieldCount; i++)
            {
                var value = reader.IsDBNull(i) ? null : reader.GetValue(i);
                row[reader.GetName(i)] = value;
            }

            rows.Add(row);
        }

        return rows;
    }

    private static async Task<List<NgcCandidate>> DiscoverCandidatesAsync(SqlConnection connection, CancellationToken ct)
    {
        const string sql = @"
SELECT TABLE_SCHEMA, TABLE_NAME, COLUMN_NAME
FROM INFORMATION_SCHEMA.COLUMNS
WHERE LOWER(COLUMN_NAME) LIKE '%leido%'
   OR LOWER(COLUMN_NAME) LIKE '%leído%'
   OR LOWER(COLUMN_NAME) LIKE '%read%'
   OR LOWER(COLUMN_NAME) LIKE '%estado%'
   OR LOWER(COLUMN_NAME) LIKE '%atendid%'
   OR LOWER(COLUMN_NAME) LIKE '%procesad%';";

        var raw = new List<(string SchemaName, string TableName, string ColumnName)>();

        await using (var cmd = new SqlCommand(sql, connection))
        await using (var reader = await cmd.ExecuteReaderAsync(ct))
        {
            while (await reader.ReadAsync(ct))
            {
                raw.Add((
                    reader.GetString(0),
                    reader.GetString(1),
                    reader.GetString(2)));
            }
        }

        var grouped = raw
            .GroupBy(x => (x.SchemaName, x.TableName))
            .Select(g =>
            {
                var estadoColumn = g
                    .Select(x => x.ColumnName)
                    .OrderByDescending(c => ScoreEstadoColumn(c))
                    .First();

                var baseScore = g.Max(x => ScoreEstadoColumn(x.ColumnName));
                var tableScore = ScoreTable(g.Key.TableName);

                return new NgcCandidate
                {
                    SchemaName = g.Key.SchemaName,
                    TableName = g.Key.TableName,
                    EstadoColumn = estadoColumn,
                    Score = baseScore + tableScore
                };
            })
            .ToList();

        return grouped;
    }

    private static int ScoreEstadoColumn(string column)
    {
        var name = (column ?? string.Empty).ToLowerInvariant();
        var score = 0;

        if (name.Contains("leido") || name.Contains("leído")) score += 100;
        if (name.Contains("read")) score += 80;
        if (name.Contains("estado")) score += 40;
        if (name.Contains("atendid")) score += 35;
        if (name.Contains("procesad")) score += 35;

        return score;
    }

    private static int ScoreTable(string table)
    {
        var name = (table ?? string.Empty).ToLowerInvariant();
        var score = 0;

        if (name.Contains("reclamo")) score += 40;
        if (name.Contains("atencion")) score += 25;
        if (name.Contains("caso")) score += 20;
        if (name.Contains("gestion")) score += 15;

        return score;
    }

    private sealed class NgcCandidate
    {
        public string SchemaName { get; set; } = string.Empty;
        public string TableName { get; set; } = string.Empty;
        public string EstadoColumn { get; set; } = string.Empty;
        public int Score { get; set; }
    }
}
