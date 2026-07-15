using System.Reflection;
using Npgsql;

namespace Dashboard.Infrastructure.Db;

/// <summary>Applies embedded .sql migration files in filename order. Idempotent via IF NOT EXISTS DDL.</summary>
public static class MigrationRunner
{
    private const int MaxConnectAttempts = 5;

    public static async Task ApplyAsync(string connectionString, CancellationToken ct = default)
    {
        var assembly = Assembly.GetExecutingAssembly();
        var resourceNames = assembly.GetManifestResourceNames()
            .Where(n => n.Contains("Migrations") && n.EndsWith(".sql"))
            .OrderBy(n => n, StringComparer.Ordinal);

        await using var conn = await OpenWithRetryAsync(connectionString, ct);

        foreach (var resourceName in resourceNames)
        {
            await using var stream = assembly.GetManifestResourceStream(resourceName)!;
            using var reader = new StreamReader(stream);
            var sql = await reader.ReadToEndAsync(ct);

            await using var cmd = new NpgsqlCommand(sql, conn);
            await cmd.ExecuteNonQueryAsync(ct);
        }
    }

    /// <summary>
    /// Retries the initial connection a few times with backoff. Guards against transient
    /// startup blips (DNS not yet resolvable, Postgres accepting TCP just after its healthcheck
    /// passes) that would otherwise crash the whole process before it ever serves a request.
    /// </summary>
    private static async Task<NpgsqlConnection> OpenWithRetryAsync(string connectionString, CancellationToken ct)
    {
        for (var attempt = 1; ; attempt++)
        {
            try
            {
                var conn = new NpgsqlConnection(connectionString);
                await conn.OpenAsync(ct);
                return conn;
            }
            catch (Exception) when (attempt < MaxConnectAttempts)
            {
                await Task.Delay(TimeSpan.FromSeconds(attempt * 2), ct);
            }
        }
    }
}
