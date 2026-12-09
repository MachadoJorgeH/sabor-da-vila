using Dapper;
using Npgsql;

namespace SaborDaVila.Api.Sales;

public class SaleRepository(NpgsqlDataSource dataSource)
{
    private const string SaleColumns = """
        id AS "Id", order_id AS "OrderId", table_label AS "TableLabel",
        origin AS "Origin", note AS "Note", total_cents AS "TotalCents",
        created_at AS "CreatedAt"
        """;

    public async Task<IReadOnlyList<Sale>> ListAsync(DateTime from, DateTime to)
    {
        const string sql = $"""
            SELECT {SaleColumns}
            FROM sales
            WHERE created_at >= @From AND created_at < @To
            ORDER BY created_at DESC
            """;

        await using var conn = await dataSource.OpenConnectionAsync();
        var sales = (await conn.QueryAsync<SaleRow>(sql, new { From = from, To = to })).ToList();
        return sales.Count == 0 ? [] : await LoadItemsAsync(conn, sales);
    }

    public async Task<Sale?> GetByIdempotencyKeyAsync(string idempotencyKey)
    {
        const string sql = $"SELECT {SaleColumns} FROM sales WHERE idempotency_key = @Key";

        await using var conn = await dataSource.OpenConnectionAsync();
        var sale = await conn.QuerySingleOrDefaultAsync<SaleRow>(sql, new { Key = idempotencyKey });
        return sale is null ? null : (await LoadItemsAsync(conn, [sale])).Single();
    }

    public async Task<Sale?> CreateAsync(SaleInput input, string? idempotencyKey)
    {
        const string insertSaleSql = $"""
            INSERT INTO sales (table_label, origin, note, total_cents, created_at, idempotency_key)
            VALUES (@TableLabel, @Origin, @Note, @TotalCents, COALESCE(@CreatedAt, now()), @IdempotencyKey)
            ON CONFLICT (idempotency_key) WHERE idempotency_key IS NOT NULL DO NOTHING
            RETURNING {SaleColumns}
            """;

        const string insertItemSql = """
            INSERT INTO sale_items (sale_id, menu_item_id, name, unit_price_cents, quantity)
            VALUES (@SaleId, NULL, @Name, @UnitPriceCents, @Quantity)
            RETURNING id AS "Id", menu_item_id AS "MenuItemId", name AS "Name",
                      unit_price_cents AS "UnitPriceCents", quantity AS "Quantity"
            """;

        await using var conn = await dataSource.OpenConnectionAsync();
        await using var tx = await conn.BeginTransactionAsync();

        var sale = await conn.QuerySingleOrDefaultAsync<SaleRow>(insertSaleSql, new
        {
            input.TableLabel,
            input.Origin,
            input.Note,
            input.TotalCents,
            input.CreatedAt,
            IdempotencyKey = idempotencyKey,
        }, tx);

        if (sale is null)
        {
            await tx.RollbackAsync();
            return null;
        }

        var savedItems = new List<SaleItem>();
        foreach (var item in input.Items)
        {
            savedItems.Add(await conn.QuerySingleAsync<SaleItem>(
                insertItemSql,
                new { SaleId = sale.Id, item.Name, item.UnitPriceCents, item.Quantity },
                tx));
        }

        await tx.CommitAsync();
        return sale.ToSale(savedItems);
    }

    private static async Task<List<Sale>> LoadItemsAsync(NpgsqlConnection conn, IReadOnlyList<SaleRow> sales)
    {
        const string sql = """
            SELECT id AS "Id", sale_id AS "SaleId", menu_item_id AS "MenuItemId",
                   name AS "Name", unit_price_cents AS "UnitPriceCents", quantity AS "Quantity"
            FROM sale_items
            WHERE sale_id = ANY(@SaleIds)
            """;

        var itemRows = await conn.QueryAsync<SaleItemRow>(sql, new { SaleIds = sales.Select(s => s.Id).ToArray() });
        var itemsBySale = itemRows
            .GroupBy(i => i.SaleId)
            .ToDictionary(g => g.Key, g => g.Select(i => i.ToItem()).ToList());

        return sales.Select(s => s.ToSale(itemsBySale.GetValueOrDefault(s.Id) ?? [])).ToList();
    }

    private record SaleRow(
        Guid Id,
        Guid? OrderId,
        string TableLabel,
        string Origin,
        string? Note,
        long TotalCents,
        DateTime CreatedAt)
    {
        public Sale ToSale(IReadOnlyList<SaleItem> items) =>
            new(Id, OrderId, TableLabel, Origin, Note, TotalCents, CreatedAt, items);
    }

    private record SaleItemRow(
        Guid Id,
        Guid SaleId,
        Guid? MenuItemId,
        string Name,
        long UnitPriceCents,
        int Quantity)
    {
        public SaleItem ToItem() => new(Id, MenuItemId, Name, UnitPriceCents, Quantity);
    }
}
