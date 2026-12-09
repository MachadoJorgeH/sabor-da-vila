using Dapper;
using Npgsql;
using SaborDaVila.Api.Database;

namespace SaborDaVila.Api.Menu;

public class MenuRepository(NpgsqlDataSource dataSource)
{
    private const string Columns = """
        id AS "Id", name AS "Name", price_cents AS "PriceCents", category AS "Category",
        photo_url AS "PhotoUrl", active AS "Active", created_at AS "CreatedAt", updated_at AS "UpdatedAt"
        """;

    public async Task<IReadOnlyList<MenuItem>> ListAsync()
    {
        const string sql = $"SELECT {Columns} FROM menu_items WHERE active ORDER BY category, name";

        await using var conn = await dataSource.OpenConnectionAsync();
        return (await conn.QueryAsync<MenuItem>(sql)).ToList();
    }

    public async Task<MenuItem?> GetByIdAsync(Guid id)
    {
        const string sql = $"SELECT {Columns} FROM menu_items WHERE id = @Id";

        await using var conn = await dataSource.OpenConnectionAsync();
        return await conn.QuerySingleOrDefaultAsync<MenuItem>(sql, new { Id = id });
    }

    public async Task<MenuItem> CreateAsync(DbSession session, MenuItemInput input)
    {
        const string sql = $"""
            INSERT INTO menu_items (name, price_cents, category)
            VALUES (@Name, @PriceCents, @Category)
            RETURNING {Columns}
            """;

        try
        {
            return await session.Connection.QuerySingleAsync<MenuItem>(sql, input, session.Transaction);
        }
        catch (PostgresException ex) when (ex.SqlState == PostgresErrorCodes.UniqueViolation)
        {
            throw new DuplicateMenuItemNameException();
        }
    }

    public async Task<MenuItem?> UpdateAsync(DbSession session, Guid id, MenuItemInput input)
    {
        const string sql = $"""
            UPDATE menu_items
            SET name = @Name, price_cents = @PriceCents, category = @Category, updated_at = now()
            WHERE id = @Id AND active
            RETURNING {Columns}
            """;

        try
        {
            return await session.Connection.QuerySingleOrDefaultAsync<MenuItem>(
                sql, new { Id = id, input.Name, input.PriceCents, input.Category }, session.Transaction);
        }
        catch (PostgresException ex) when (ex.SqlState == PostgresErrorCodes.UniqueViolation)
        {
            throw new DuplicateMenuItemNameException();
        }
    }

    public Task<MenuItem?> UpdatePhotoAsync(DbSession session, Guid id, string? photoUrl)
    {
        const string sql = $"""
            UPDATE menu_items
            SET photo_url = @PhotoUrl, updated_at = now()
            WHERE id = @Id AND active
            RETURNING {Columns}
            """;

        return session.Connection.QuerySingleOrDefaultAsync<MenuItem>(
            sql, new { Id = id, PhotoUrl = photoUrl }, session.Transaction);
    }

    public Task<MenuItem?> DeactivateAsync(DbSession session, Guid id)
    {
        const string sql = $"""
            UPDATE menu_items SET active = false, updated_at = now()
            WHERE id = @Id AND active
            RETURNING {Columns}
            """;

        return session.Connection.QuerySingleOrDefaultAsync<MenuItem>(sql, new { Id = id }, session.Transaction);
    }
}
