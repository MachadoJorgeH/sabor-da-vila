using System.Net.Http.Headers;
using System.Net.Http.Json;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.DependencyInjection;
using Npgsql;
using SaborDaVila.Api.Auth;
using Testcontainers.PostgreSql;

namespace SaborDaVila.Api.Tests.Infrastructure;

public sealed class ApiFactory : WebApplicationFactory<Program>, IAsyncLifetime
{
    private const string JwtSecret = "chave-de-teste-com-tamanho-suficiente-para-hmac-sha256";
    private const string TestPassword = "senha-de-teste-123";

    private readonly PostgreSqlContainer _postgres = new PostgreSqlBuilder("postgres:16-alpine").Build();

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

    public async Task<HttpClient> CreateClientAsAsync(string role)
    {
        var email = $"{role}-{Guid.NewGuid():N}@teste.local";

        using (var scope = Services.CreateScope())
        {
            var auth = scope.ServiceProvider.GetRequiredService<AuthService>();
            await auth.CreateUserAsync(email, TestPassword, $"Usuário {role}", role);
        }

        var client = CreateClient();
        var response = await client.PostAsJsonAsync("/api/auth/login", new LoginInput(email, TestPassword));
        response.EnsureSuccessStatusCode();
        var login = await response.Content.ReadFromJsonAsync<LoginResult>()
            ?? throw new InvalidOperationException("login returned an empty body");

        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", login.Token);
        return client;
    }

    private async Task ApplyMigrationsAsync()
    {
        var migrationsDir = FindMigrationsDirectory();
        var scripts = Directory.GetFiles(migrationsDir, "*.up.sql").Order(StringComparer.Ordinal);

        await using var conn = new NpgsqlConnection(ConnectionString);
        await conn.OpenAsync();

        foreach (var script in scripts)
        {
            await using var command = new NpgsqlCommand(await File.ReadAllTextAsync(script), conn);
            await command.ExecuteNonQueryAsync();
        }
    }

    private static string FindMigrationsDirectory()
    {
        for (var dir = new DirectoryInfo(AppContext.BaseDirectory); dir is not null; dir = dir.Parent)
        {
            var candidate = Path.Combine(dir.FullName, "backend", "migrations");
            if (Directory.Exists(candidate))
                return candidate;
        }

        throw new DirectoryNotFoundException("backend/migrations not found above the test output directory");
    }
}
