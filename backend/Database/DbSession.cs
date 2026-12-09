using Npgsql;

namespace SaborDaVila.Api.Database;

public sealed class DbSession : IAsyncDisposable
{
    private DbSession(NpgsqlConnection connection, NpgsqlTransaction transaction)
    {
        Connection = connection;
        Transaction = transaction;
    }

    public NpgsqlConnection Connection { get; }
    public NpgsqlTransaction Transaction { get; }

    public static async Task<DbSession> BeginAsync(NpgsqlDataSource dataSource)
    {
        var connection = await dataSource.OpenConnectionAsync();
        var transaction = await connection.BeginTransactionAsync();
        return new DbSession(connection, transaction);
    }

    public Task CommitAsync() => Transaction.CommitAsync();

    public async ValueTask DisposeAsync()
    {
        await Transaction.DisposeAsync();
        await Connection.DisposeAsync();
    }
}

public sealed class DbSessionFactory(NpgsqlDataSource dataSource)
{
    public Task<DbSession> BeginAsync() => DbSession.BeginAsync(dataSource);
}
