using Dapper;
using Npgsql;
using SaborDaVila.Api.Database;

namespace SaborDaVila.Api.Orders;

public class OrderRepository(NpgsqlDataSource dataSource)
{
    private const string OrderColumns = """
        id AS "Id", table_label AS "TableLabel", origin AS "Origin",
        status AS "Status", note AS "Note",
        created_at AS "CreatedAt", updated_at AS "UpdatedAt"
        """;

    private const string ItemColumns = """
        id AS "Id", order_id AS "OrderId", menu_item_id AS "MenuItemId",
        name AS "Name", unit_price_cents AS "UnitPriceCents", quantity AS "Quantity"
        """;

    public async Task<Order?> CreateAsync(
        string tableLabel,
        string origin,
        string? note,
        IReadOnlyList<OrderItemToCreate> items,
        string? idempotencyKey)
    {
        const string insertOrderSql = $"""
            INSERT INTO orders (table_label, origin, note, idempotency_key)
            VALUES (@TableLabel, @Origin, @Note, @IdempotencyKey)
            ON CONFLICT (idempotency_key) WHERE idempotency_key IS NOT NULL DO NOTHING
            RETURNING {OrderColumns}
            """;

        const string insertItemSql = """
            INSERT INTO order_items (order_id, menu_item_id, name, unit_price_cents, quantity)
            VALUES (@OrderId, @MenuItemId, @Name, @UnitPriceCents, @Quantity)
            RETURNING id AS "Id", menu_item_id AS "MenuItemId", name AS "Name",
                      unit_price_cents AS "UnitPriceCents", quantity AS "Quantity"
            """;

        await using var conn = await dataSource.OpenConnectionAsync();
        await using var tx = await conn.BeginTransactionAsync();

        var order = await conn.QuerySingleOrDefaultAsync<OrderRow>(
            insertOrderSql,
            new { TableLabel = tableLabel, Origin = origin, Note = note, IdempotencyKey = idempotencyKey },
            tx);

        if (order is null)
        {
            await tx.RollbackAsync();
            return null;
        }

        var savedItems = new List<OrderItem>();
        foreach (var item in items)
        {
            savedItems.Add(await conn.QuerySingleAsync<OrderItem>(
                insertItemSql,
                new { OrderId = order.Id, item.MenuItemId, item.Name, item.UnitPriceCents, item.Quantity },
                tx));
        }

        await tx.CommitAsync();
        return order.ToOrder(savedItems);
    }

    public async Task<Order?> GetByIdAsync(Guid id)
    {
        const string sql = $"SELECT {OrderColumns} FROM orders WHERE id = @Id";

        await using var conn = await dataSource.OpenConnectionAsync();
        var order = await conn.QuerySingleOrDefaultAsync<OrderRow>(sql, new { Id = id });
        return order is null ? null : (await LoadItemsAsync(conn, [order])).Single();
    }

    public async Task<Order?> GetByIdempotencyKeyAsync(string idempotencyKey)
    {
        const string sql = $"SELECT {OrderColumns} FROM orders WHERE idempotency_key = @Key";

        await using var conn = await dataSource.OpenConnectionAsync();
        var order = await conn.QuerySingleOrDefaultAsync<OrderRow>(sql, new { Key = idempotencyKey });
        return order is null ? null : (await LoadItemsAsync(conn, [order])).Single();
    }

    public async Task<bool> AdvanceStatusAsync(Guid id, string expectedStatus, string nextStatus)
    {
        const string updateStatusSql = """
            UPDATE orders SET status = @Next, updated_at = now()
            WHERE id = @Id AND status = @Expected
            """;

        const string insertSaleSql = """
            INSERT INTO sales (order_id, table_label, origin, note, total_cents)
            SELECT o.id, o.table_label, o.origin, o.note,
                   COALESCE((SELECT SUM(i.unit_price_cents * i.quantity) FROM order_items i WHERE i.order_id = o.id), 0)
            FROM orders o
            WHERE o.id = @Id
            RETURNING id
            """;

        const string insertSaleItemsSql = """
            INSERT INTO sale_items (sale_id, menu_item_id, name, unit_price_cents, quantity)
            SELECT @SaleId, menu_item_id, name, unit_price_cents, quantity
            FROM order_items
            WHERE order_id = @Id
            """;

        await using var conn = await dataSource.OpenConnectionAsync();
        await using var tx = await conn.BeginTransactionAsync();

        var affected = await conn.ExecuteAsync(
            updateStatusSql, new { Id = id, Expected = expectedStatus, Next = nextStatus }, tx);

        if (affected == 0)
        {
            await tx.RollbackAsync();
            return false;
        }

        if (nextStatus == OrderStatus.Delivered)
        {
            var saleId = await conn.QuerySingleAsync<Guid>(insertSaleSql, new { Id = id }, tx);
            await conn.ExecuteAsync(insertSaleItemsSql, new { SaleId = saleId, Id = id }, tx);
        }

        await tx.CommitAsync();
        return true;
    }

    public async Task<IReadOnlyList<Order>> ListAsync(DateTime since)
    {
        const string sql = $"""
            SELECT {OrderColumns}
            FROM orders
            WHERE created_at >= @Since OR status <> 'delivered'
            ORDER BY created_at
            """;

        await using var conn = await dataSource.OpenConnectionAsync();
        var orders = (await conn.QueryAsync<OrderRow>(sql, new { Since = since })).ToList();
        return orders.Count == 0 ? [] : await LoadItemsAsync(conn, orders);
    }

    public async Task<Order?> GetForUpdateAsync(DbSession session, Guid id)
    {
        const string sql = $"SELECT {OrderColumns} FROM orders WHERE id = @Id FOR UPDATE";

        var order = await session.Connection.QuerySingleOrDefaultAsync<OrderRow>(sql, new { Id = id }, session.Transaction);
        return order is null ? null : (await LoadItemsAsync(session.Connection, [order], session.Transaction)).Single();
    }

    public Task<long?> DeleteSaleOfOrderAsync(DbSession session, Guid orderId)
    {
        const string sql = "DELETE FROM sales WHERE order_id = @OrderId RETURNING total_cents";
        return session.Connection.QuerySingleOrDefaultAsync<long?>(sql, new { OrderId = orderId }, session.Transaction);
    }

    public async Task DeleteAsync(DbSession session, Guid id)
    {
        const string sql = "DELETE FROM orders WHERE id = @Id";
        await session.Connection.ExecuteAsync(sql, new { Id = id }, session.Transaction);
    }

    private static async Task<List<Order>> LoadItemsAsync(
        NpgsqlConnection conn, IReadOnlyList<OrderRow> orders, NpgsqlTransaction? transaction = null)
    {
        const string sql = $"SELECT {ItemColumns} FROM order_items WHERE order_id = ANY(@OrderIds)";

        var itemRows = await conn.QueryAsync<OrderItemRow>(
            sql, new { OrderIds = orders.Select(o => o.Id).ToArray() }, transaction);
        var itemsByOrder = itemRows
            .GroupBy(i => i.OrderId)
            .ToDictionary(g => g.Key, g => g.Select(i => i.ToItem()).ToList());

        return orders.Select(o => o.ToOrder(itemsByOrder.GetValueOrDefault(o.Id) ?? [])).ToList();
    }

    private record OrderItemRow(
        Guid Id,
        Guid OrderId,
        Guid? MenuItemId,
        string Name,
        long UnitPriceCents,
        int Quantity)
    {
        public OrderItem ToItem() => new(Id, MenuItemId, Name, UnitPriceCents, Quantity);
    }

    private record OrderRow(
        Guid Id,
        string TableLabel,
        string Origin,
        string Status,
        string? Note,
        DateTime CreatedAt,
        DateTime UpdatedAt)
    {
        public Order ToOrder(IReadOnlyList<OrderItem> items) =>
            new(Id, TableLabel, Origin, Status, Note, CreatedAt, UpdatedAt, items);
    }
}
