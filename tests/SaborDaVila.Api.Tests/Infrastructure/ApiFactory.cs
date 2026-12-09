using System.Net.Http.Headers;
using Dapper;
using System.Net.Http.Json;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging.Abstractions;
using Npgsql;
using SaborDaVila.Api.Auth;
using SaborDaVila.Api.Database;
using Testcontainers.PostgreSql;

namespace SaborDaVila.Api.Tests.Infrastructure;

public sealed class ApiFactory : WebApplicationFactory<Program>, IAsyncLifetime
{
    private const string JwtSecret = "chave-de-teste-com-tamanho-suficiente-para-hmac-sha256";
    private const string TestPassword = "senha-de-teste-123";

    private readonly PostgreSqlContainer _postgres = new PostgreSqlBuilder("postgres:18-alpine").Build();

    private readonly string _uploadsPath =
        Path.Combine(Path.GetTempPath(), "sabor-da-vila-tests", Guid.NewGuid().ToString("N"));

    public string ConnectionString => _postgres.GetConnectionString();

    public async Task InitializeAsync()
    {
        await _postgres.StartAsync();
        await ApplyMigrationsAsync();
    }

    async Task IAsyncLifetime.DisposeAsync()
    {
        await base.DisposeAsync();
        await _postgres.DisposeAsync();
        if (Directory.Exists(_uploadsPath))
            Directory.Delete(_uploadsPath, recursive: true);
    }

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment("Testing");
        builder.UseSetting("ConnectionStrings:Postgres", ConnectionString);
        builder.UseSetting("Jwt:Secret", JwtSecret);
        builder.UseSetting("Jwt:Issuer", "SaborDaVila");
        builder.UseSetting("Storage:UploadsPath", _uploadsPath);
        builder.UseSetting("RateLimiting:LoginPermitLimit", "100000");
    }

    public async Task<T> ScalarAsync<T>(string sql, object? parameters = null)
    {
        await using var conn = new NpgsqlConnection(ConnectionString);
        return await conn.ExecuteScalarAsync<T>(sql, parameters) ?? throw new InvalidOperationException("query returned null");
    }

    public async Task<int> ExecuteAsync(string sql, object? parameters = null)
    {
        await using var conn = new NpgsqlConnection(ConnectionString);
        return await conn.ExecuteAsync(sql, parameters);
    }

    public async Task ResetDatabaseAsync()
    {
        await using var conn = new NpgsqlConnection(ConnectionString);
        await conn.OpenAsync();

        await using var listTables = new NpgsqlCommand(
            "SELECT string_agg(format('%I', tablename), ', ') FROM pg_tables WHERE schemaname = 'public'",
            conn);
        var tables = (string?)await listTables.ExecuteScalarAsync();
        if (string.IsNullOrEmpty(tables)) return;

        await using var truncate = new NpgsqlCommand($"TRUNCATE {tables} RESTART IDENTITY CASCADE", conn);
        await truncate.ExecuteNonQueryAsync();
    }

    public async Task<HttpClient> CreateClientAsAsync(string role) => (await CreateUserAndClientAsync(role)).Client;

    public async Task<(HttpClient Client, LoginResult Login)> CreateUserAndClientAsync(string role, string? email = null)
    {
        email ??= $"{role}-{Guid.NewGuid():N}@teste.local";
        await CreateUserAsync(email, role);

        var client = CreateClient();
        var login = await LoginAsync(client, email, TestPassword);
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", login.Token);
        return (client, login);
    }

    public async Task CreateUserAsync(string email, string role)
    {
        using var scope = Services.CreateScope();
        var auth = scope.ServiceProvider.GetRequiredService<AuthService>();
        await auth.CreateUserAsync(email, TestPassword, $"Usuário {role}", role);
    }

    public static string Password => TestPassword;

    private static async Task<LoginResult> LoginAsync(HttpClient client, string email, string password)
    {
        var response = await client.PostAsJsonAsync("/api/auth/login", new LoginInput(email, password));
        response.EnsureSuccessStatusCode();
        return await response.Content.ReadFromJsonAsync<LoginResult>()
            ?? throw new InvalidOperationException("login returned an empty body");
    }

    public async Task<string> CreateEmptyDatabaseAsync()
    {
        var name = $"db_{Guid.NewGuid():N}";
        await using (var conn = new NpgsqlConnection(ConnectionString))
        {
            await conn.OpenAsync();
            await using var create = new NpgsqlCommand($"CREATE DATABASE {name}", conn);
            await create.ExecuteNonQueryAsync();
        }

        return new NpgsqlConnectionStringBuilder(ConnectionString) { Database = name }.ConnectionString;
    }

    private async Task ApplyMigrationsAsync()
    {
        await using var dataSource = NpgsqlDataSource.Create(ConnectionString);
        await new MigrationRunner(dataSource, NullLogger<MigrationRunner>.Instance).RunAsync();
    }
}
