using Dapper;
using Npgsql;
using SaborDaVila.Api.Database;

namespace SaborDaVila.Api.Inventory;

public class InventoryRepository(NpgsqlDataSource dataSource)
{
    private const string Columns = """
        id AS "Id", name AS "Name", quantity AS "Quantity", unit AS "Unit",
        cost_cents AS "CostCents", created_at AS "CreatedAt"
        """;

    public async Task<IReadOnlyList<InventoryItem>> ListAsync()
    {
        const string sql = $"SELECT {Columns} FROM inventory_items ORDER BY created_at DESC";

        await using var conn = await dataSource.OpenConnectionAsync();
        return (await conn.QueryAsync<InventoryItem>(sql)).ToList();
    }

    public async Task<InventoryItem?> GetByIdAsync(Guid id)
    {
        const string sql = $"SELECT {Columns} FROM inventory_items WHERE id = @Id";

        await using var conn = await dataSource.OpenConnectionAsync();
        return await conn.QuerySingleOrDefaultAsync<InventoryItem>(sql, new { Id = id });
    }

    public Task<InventoryItem> CreateAsync(DbSession session, InventoryItemInput input)
    {
        const string sql = $"""
            INSERT INTO inventory_items (name, quantity, unit, cost_cents)
            VALUES (@Name, @Quantity, @Unit, @CostCents)
            RETURNING {Columns}
            """;

        return session.Connection.QuerySingleAsync<InventoryItem>(sql, input, session.Transaction);
    }

    public Task<InventoryItem?> UpdateAsync(DbSession session, Guid id, InventoryItemInput input)
    {
        const string sql = $"""
            UPDATE inventory_items
            SET name = @Name, quantity = @Quantity, unit = @Unit, cost_cents = @CostCents
            WHERE id = @Id
            RETURNING {Columns}
            """;

        return session.Connection.QuerySingleOrDefaultAsync<InventoryItem>(
            sql, new { Id = id, input.Name, input.Quantity, input.Unit, input.CostCents }, session.Transaction);
    }

    public Task<InventoryItem?> DeleteAsync(DbSession session, Guid id)
    {
        const string sql = $"DELETE FROM inventory_items WHERE id = @Id RETURNING {Columns}";

        return session.Connection.QuerySingleOrDefaultAsync<InventoryItem>(sql, new { Id = id }, session.Transaction);
    }
}
