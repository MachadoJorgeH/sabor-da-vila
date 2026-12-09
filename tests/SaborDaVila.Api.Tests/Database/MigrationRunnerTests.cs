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
