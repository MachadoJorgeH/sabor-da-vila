using Dapper;
using Npgsql;
using SaborDaVila.Api.Database;

namespace SaborDaVila.Api.Expenses;

public class ExpenseRepository(NpgsqlDataSource dataSource)
{
    private const string Columns = """
        id AS "Id", description AS "Description", category AS "Category",
        amount_cents AS "AmountCents", created_at AS "CreatedAt"
        """;

    public async Task<IReadOnlyList<Expense>> ListAsync()
    {
        const string sql = $"SELECT {Columns} FROM expenses ORDER BY created_at DESC";

        await using var conn = await dataSource.OpenConnectionAsync();
        return (await conn.QueryAsync<Expense>(sql)).ToList();
    }

    public async Task<Expense?> GetByIdAsync(Guid id)
    {
        const string sql = $"SELECT {Columns} FROM expenses WHERE id = @Id";

        await using var conn = await dataSource.OpenConnectionAsync();
        return await conn.QuerySingleOrDefaultAsync<Expense>(sql, new { Id = id });
    }

    public Task<Expense> CreateAsync(DbSession session, ExpenseInput input)
    {
        const string sql = $"""
            INSERT INTO expenses (description, category, amount_cents, created_at)
            VALUES (@Description, @Category, @AmountCents, COALESCE(@CreatedAt, now()))
            RETURNING {Columns}
            """;

        return session.Connection.QuerySingleAsync<Expense>(sql, input, session.Transaction);
    }

    public Task<Expense?> UpdateAsync(DbSession session, Guid id, ExpenseInput input)
    {
        const string sql = $"""
            UPDATE expenses
            SET description = @Description, category = @Category, amount_cents = @AmountCents,
                created_at = COALESCE(@CreatedAt, created_at)
            WHERE id = @Id
            RETURNING {Columns}
            """;

        return session.Connection.QuerySingleOrDefaultAsync<Expense>(
            sql,
            new { Id = id, input.Description, input.Category, input.AmountCents, input.CreatedAt },
            session.Transaction);
    }

    public Task<Expense?> DeleteAsync(DbSession session, Guid id)
    {
        const string sql = $"DELETE FROM expenses WHERE id = @Id RETURNING {Columns}";

        return session.Connection.QuerySingleOrDefaultAsync<Expense>(sql, new { Id = id }, session.Transaction);
    }
}
