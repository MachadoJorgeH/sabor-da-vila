using SaborDaVila.Api.Audit;
using SaborDaVila.Api.Common;
using SaborDaVila.Api.Database;

namespace SaborDaVila.Api.Inventory;

public class InventoryService(InventoryRepository repository, DbSessionFactory db, AuditService audit)
{
    public Task<IReadOnlyList<InventoryItem>> ListAsync() => repository.ListAsync();

    public Task<InventoryItem?> GetByIdAsync(Guid id) => repository.GetByIdAsync(id);

    public async Task<InventoryItem> CreateAsync(InventoryItemInput input)
    {
        var error = input.Validate();
        if (error is not null)
            throw new ValidationException(error);

        await using var session = await db.BeginAsync();
        var created = await repository.CreateAsync(session, input);
        await audit.RecordAsync(session, "create", "inventory",
            $"adicionou '{created.Name}' ao estoque ({Describe(created)})");
        await session.CommitAsync();
        return created;
    }

    public async Task<InventoryItem?> UpdateAsync(Guid id, InventoryItemInput input)
    {
        var error = input.Validate();
        if (error is not null)
            throw new ValidationException(error);

        await using var session = await db.BeginAsync();
        var updated = await repository.UpdateAsync(session, id, input);
        if (updated is null)
            return null;

        await audit.RecordAsync(session, "update", "inventory",
            $"atualizou '{updated.Name}' no estoque ({Describe(updated)})");
        await session.CommitAsync();
        return updated;
    }

    public async Task<bool> DeleteAsync(Guid id)
    {
        await using var session = await db.BeginAsync();
        var deleted = await repository.DeleteAsync(session, id);
        if (deleted is null)
            return false;

        await audit.RecordAsync(session, "delete", "inventory",
            $"removeu '{deleted.Name}' do estoque ({Describe(deleted)})");
        await session.CommitAsync();
        return true;
    }

    private static string Describe(InventoryItem item) =>
        $"{item.Quantity:0.###} {item.Unit}, custo {AuditService.Money(item.CostCents)}";
}
