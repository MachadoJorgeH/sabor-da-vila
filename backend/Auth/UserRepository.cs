using Dapper;
using Npgsql;
using SaborDaVila.Api.Database;

namespace SaborDaVila.Api.Auth;

public class UserRepository(NpgsqlDataSource dataSource)
{
    private const string Columns = """
        id AS "Id", email AS "Email", password_hash AS "PasswordHash",
        name AS "Name", role AS "Role", created_at AS "CreatedAt"
        """;

    public async Task<User?> GetByEmailAsync(string email)
    {
        const string sql = $"SELECT {Columns} FROM users WHERE lower(email) = @Email";

        await using var conn = await dataSource.OpenConnectionAsync();
        return await conn.QuerySingleOrDefaultAsync<User>(sql, new { Email = email });
    }

    public async Task<User?> GetByIdAsync(Guid id)
    {
        const string sql = $"SELECT {Columns} FROM users WHERE id = @Id";

        await using var conn = await dataSource.OpenConnectionAsync();
        return await conn.QuerySingleOrDefaultAsync<User>(sql, new { Id = id });
    }

    public async Task<IReadOnlyList<User>> ListAsync()
    {
        const string sql = $"SELECT {Columns} FROM users ORDER BY created_at";

        await using var conn = await dataSource.OpenConnectionAsync();
        return (await conn.QueryAsync<User>(sql)).ToList();
    }

    public async Task<User> CreateAsync(DbSession session, string email, string passwordHash, string name, string role)
    {
        const string sql = $"""
            INSERT INTO users (email, password_hash, name, role)
            VALUES (@Email, @PasswordHash, @Name, @Role)
            RETURNING {Columns}
            """;

        try
        {
            return await session.Connection.QuerySingleAsync<User>(sql,
                new { Email = email, PasswordHash = passwordHash, Name = name, Role = role },
                session.Transaction);
        }
        catch (PostgresException ex) when (ex.SqlState == PostgresErrorCodes.UniqueViolation)
        {
            throw new DuplicateEmailException();
        }
    }

    public async Task<int> LockAdminsAsync(DbSession session)
    {
        const string sql = "SELECT id FROM users WHERE role = 'admin' FOR UPDATE";
        var admins = await session.Connection.QueryAsync<Guid>(sql, transaction: session.Transaction);
        return admins.Count();
    }

    public Task<User?> GetForUpdateAsync(DbSession session, Guid id)
    {
        const string sql = $"SELECT {Columns} FROM users WHERE id = @Id FOR UPDATE";
        return session.Connection.QuerySingleOrDefaultAsync<User>(sql, new { Id = id }, session.Transaction);
    }

    public Task<User?> UpdateAsync(DbSession session, Guid id, string name, string role, string? passwordHash)
    {
        const string sql = $"""
            UPDATE users
            SET name = @Name, role = @Role,
                password_hash = COALESCE(@PasswordHash, password_hash)
            WHERE id = @Id
            RETURNING {Columns}
            """;

        return session.Connection.QuerySingleOrDefaultAsync<User>(sql,
            new { Id = id, Name = name, Role = role, PasswordHash = passwordHash },
            session.Transaction);
    }

    public Task DeleteAsync(DbSession session, Guid id)
    {
        const string sql = "DELETE FROM users WHERE id = @Id";
        return session.Connection.ExecuteAsync(sql, new { Id = id }, session.Transaction);
    }
}
