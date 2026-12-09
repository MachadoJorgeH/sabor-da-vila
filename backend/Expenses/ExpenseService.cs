using SaborDaVila.Api.Audit;
using SaborDaVila.Api.Common;
using SaborDaVila.Api.Database;

namespace SaborDaVila.Api.Expenses;

public class ExpenseService(ExpenseRepository repository, DbSessionFactory db, AuditService audit)
{
    public Task<IReadOnlyList<Expense>> ListAsync() => repository.ListAsync();

    public Task<Expense?> GetByIdAsync(Guid id) => repository.GetByIdAsync(id);

    public async Task<Expense> CreateAsync(ExpenseInput input)
    {
        var error = input.Validate();
        if (error is not null)
            throw new ValidationException(error);

        await using var session = await db.BeginAsync();
        var created = await repository.CreateAsync(session, input);
        await audit.RecordAsync(session, "create", "expense", $"lançou o gasto {Describe(created)}");
        await session.CommitAsync();
        return created;
    }

    public async Task<Expense?> UpdateAsync(Guid id, ExpenseInput input)
    {
        var error = input.Validate();
        if (error is not null)
            throw new ValidationException(error);

        var before = await repository.GetByIdAsync(id);

        await using var session = await db.BeginAsync();
        var updated = await repository.UpdateAsync(session, id, input);
        if (updated is null)
            return null;

        var description = before is null
            ? $"atualizou o gasto {Describe(updated)}"
            : $"atualizou o gasto {Describe(before)} → {Describe(updated)}";
        await audit.RecordAsync(session, "update", "expense", description);
        await session.CommitAsync();
        return updated;
    }

    public async Task<bool> DeleteAsync(Guid id)
    {
        await using var session = await db.BeginAsync();
        var deleted = await repository.DeleteAsync(session, id);
        if (deleted is null)
            return false;

        await audit.RecordAsync(session, "delete", "expense", $"removeu o gasto {Describe(deleted)}");
        await session.CommitAsync();
        return true;
    }

    private static string Describe(Expense expense) =>
        $"'{expense.Description}' ({expense.Category}, {AuditService.Money(expense.AmountCents)})";
}
