using System.Globalization;
using Dapper;
using Npgsql;

namespace SaborDaVila.Api.Database;

public sealed class MigrationRunner(NpgsqlDataSource dataSource, ILogger<MigrationRunner> logger)
{
    private const long AdvisoryLockKey = 72_126_409_031;

    public static string DefaultDirectory => Path.Combine(AppContext.BaseDirectory, "migrations");

    public async Task<int> RunAsync(string? directory = null, CancellationToken cancellationToken = default)
    {
        var migrations = LoadMigrations(directory ?? DefaultDirectory);

        await using var conn = await dataSource.OpenConnectionAsync(cancellationToken);
        await conn.ExecuteAsync("SELECT pg_advisory_lock(@Key)", new { Key = AdvisoryLockKey });

        try
        {
            await conn.ExecuteAsync(
                "CREATE TABLE IF NOT EXISTS schema_migrations (version BIGINT NOT NULL PRIMARY KEY, dirty BOOLEAN NOT NULL)");

            var state = await conn.QuerySingleOrDefaultAsync<SchemaState>(
                "SELECT version AS \"Version\", dirty AS \"Dirty\" FROM schema_migrations ORDER BY version DESC LIMIT 1");

            if (state is { Dirty: true })
                throw new InvalidOperationException(
                    $"schema_migrations is dirty at version {state.Version}; fix the schema manually before migrating");

            var current = state?.Version ?? 0;
            var applied = 0;

            foreach (var migration in migrations.Where(m => m.Version > current))
            {
                await using var tx = await conn.BeginTransactionAsync(cancellationToken);
                await conn.ExecuteAsync(migration.Sql, transaction: tx);
                await conn.ExecuteAsync("DELETE FROM schema_migrations", transaction: tx);
                await conn.ExecuteAsync(
                    "INSERT INTO schema_migrations (version, dirty) VALUES (@Version, false)",
                    new { migration.Version },
                    tx);
                await tx.CommitAsync(cancellationToken);

                logger.LogInformation("applied migration {Version} ({Name})", migration.Version, migration.Name);
                applied++;
            }

            return applied;
        }
        finally
        {
            await conn.ExecuteAsync("SELECT pg_advisory_unlock(@Key)", new { Key = AdvisoryLockKey });
        }
    }

    private static List<Migration> LoadMigrations(string directory)
    {
        if (!Directory.Exists(directory))
            throw new DirectoryNotFoundException($"migrations directory not found: {directory}");

        var migrations = Directory.GetFiles(directory, "*.up.sql")
            .Select(path =>
            {
                var name = Path.GetFileName(path);
                var version = long.Parse(name[..name.IndexOf('_')], CultureInfo.InvariantCulture);
                return new Migration(version, name, File.ReadAllText(path));
            })
            .OrderBy(m => m.Version)
            .ToList();

        var duplicated = migrations.GroupBy(m => m.Version).FirstOrDefault(g => g.Count() > 1);
        if (duplicated is not null)
            throw new InvalidOperationException($"duplicated migration version {duplicated.Key}");

        return migrations;
    }

    private sealed record Migration(long Version, string Name, string Sql);

    private sealed record SchemaState(long Version, bool Dirty);
}
