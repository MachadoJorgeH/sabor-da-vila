using Dapper;
using Microsoft.Extensions.Logging.Abstractions;
using Npgsql;
using SaborDaVila.Api.Database;
using SaborDaVila.Api.Tests.Infrastructure;

namespace SaborDaVila.Api.Tests.Database;

[Collection(ApiCollection.Name)]
public class MigrationRunnerTests(ApiFactory factory)
{
    [Fact]
    public async Task Applies_every_migration_on_an_empty_database_and_records_the_last_version()
    {
        await using var dataSource = NpgsqlDataSource.Create(await factory.CreateEmptyDatabaseAsync());

        var applied = await NewRunner(dataSource).RunAsync();

        await using var conn = await dataSource.OpenConnectionAsync();
        var version = await conn.QuerySingleAsync<long>("SELECT version FROM schema_migrations");
        Assert.Equal(LatestVersion(), version);
        Assert.Equal(MigrationCount(), applied);
    }

    [Fact]
    public async Task Running_twice_applies_nothing_the_second_time()
    {
        await using var dataSource = NpgsqlDataSource.Create(await factory.CreateEmptyDatabaseAsync());
        await NewRunner(dataSource).RunAsync();

        var applied = await NewRunner(dataSource).RunAsync();

        Assert.Equal(0, applied);
    }

    [Fact]
    public async Task Continues_from_the_version_left_by_golang_migrate()
    {
        await using var dataSource = NpgsqlDataSource.Create(await factory.CreateEmptyDatabaseAsync());
        var legacy = CopyMigrationsUpTo(7);
        await NewRunner(dataSource).RunAsync(legacy);

        var applied = await NewRunner(dataSource).RunAsync();

        Assert.Equal(MigrationCount() - 7, applied);
    }

    [Fact]
    public async Task Refuses_to_run_on_a_dirty_database()
    {
        await using var dataSource = NpgsqlDataSource.Create(await factory.CreateEmptyDatabaseAsync());
        await using (var conn = await dataSource.OpenConnectionAsync())
        {
            await conn.ExecuteAsync("CREATE TABLE schema_migrations (version BIGINT NOT NULL PRIMARY KEY, dirty BOOLEAN NOT NULL)");
            await conn.ExecuteAsync("INSERT INTO schema_migrations VALUES (3, true)");
        }

        await Assert.ThrowsAsync<InvalidOperationException>(() => NewRunner(dataSource).RunAsync());
    }

    [Fact]
    public async Task A_failing_migration_is_rolled_back_and_keeps_the_previous_version()
    {
        await using var dataSource = NpgsqlDataSource.Create(await factory.CreateEmptyDatabaseAsync());
        var directory = CopyMigrationsUpTo(2);
        await File.WriteAllTextAsync(Path.Combine(directory, "000003_broken.up.sql"),
            "CREATE TABLE should_not_exist (id INT); SELECT * FROM missing_table;");

        await Assert.ThrowsAsync<PostgresException>(() => NewRunner(dataSource).RunAsync(directory));

        await using var conn = await dataSource.OpenConnectionAsync();
        Assert.Equal(2, await conn.QuerySingleAsync<long>("SELECT version FROM schema_migrations"));
        Assert.Null(await conn.QuerySingleOrDefaultAsync<string>("SELECT to_regclass('should_not_exist')::text"));
    }

    [Fact]
    public async Task The_data_fix_removes_only_the_test_sale_and_trims_menu_names()
    {
        await using var dataSource = NpgsqlDataSource.Create(await factory.CreateEmptyDatabaseAsync());
        await NewRunner(dataSource).RunAsync(CopyMigrationsUpTo(10));
        await using (var conn = await dataSource.OpenConnectionAsync())
        {
            await conn.ExecuteAsync("""
                INSERT INTO menu_items (name, price_cents, category) VALUES ('Pizza Bacon - Grande ', 5000, 'Pizzas');
                INSERT INTO sales (table_label, origin, total_cents, created_at) VALUES
                    ('Mesa 5', 'hall', 6690, '2026-12-09 22:17:00+00'),
                    ('Mesa 5', 'hall', 6690, '2026-12-11 22:17:00+00'),
                    ('Balcão', 'hall', 6690, '2026-12-09 22:30:00+00');
                """);
        }

        await NewRunner(dataSource).RunAsync();

        await using var check = await dataSource.OpenConnectionAsync();
        Assert.Equal(2L, await check.QuerySingleAsync<long>("SELECT count(*) FROM sales"));
        Assert.Equal(0L, await check.QuerySingleAsync<long>(
            "SELECT count(*) FROM sales WHERE table_label = 'Mesa 5' AND created_at < '2026-12-10'"));
        Assert.Equal("Pizza Bacon - Grande", await check.QuerySingleAsync<string>("SELECT name FROM menu_items"));
        Assert.Equal(1L, await check.QuerySingleAsync<long>("SELECT count(*) FROM audit_log WHERE entity = 'sale'"));
    }

    private static MigrationRunner NewRunner(NpgsqlDataSource dataSource) =>
        new(dataSource, NullLogger<MigrationRunner>.Instance);

    private static string[] UpScripts() =>
        Directory.GetFiles(MigrationRunner.DefaultDirectory, "*.up.sql");

    private static int MigrationCount() => UpScripts().Length;

    private static long LatestVersion() =>
        UpScripts().Select(p => long.Parse(Path.GetFileName(p)[..6])).Max();

    private static string CopyMigrationsUpTo(long version)
    {
        var directory = Path.Combine(Path.GetTempPath(), "sabor-da-vila-tests", Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(directory);
        foreach (var script in UpScripts().Where(p => long.Parse(Path.GetFileName(p)[..6]) <= version))
            File.Copy(script, Path.Combine(directory, Path.GetFileName(script)));
        return directory;
    }
}
