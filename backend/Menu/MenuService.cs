using SaborDaVila.Api.Audit;
using SaborDaVila.Api.Common;
using SaborDaVila.Api.Database;
using SaborDaVila.Api.Storage;

namespace SaborDaVila.Api.Menu;

public class MenuService(MenuRepository repository, DbSessionFactory db, AuditService audit, PhotoStorage photos)
{
    public Task<IReadOnlyList<MenuItem>> ListAsync() => repository.ListAsync();

    public Task<MenuItem?> GetByIdAsync(Guid id) => repository.GetByIdAsync(id);

    public async Task<MenuItem> CreateAsync(MenuItemInput input)
    {
        input = input.Normalized();
        var error = input.Validate();
        if (error is not null)
            throw new ValidationException(error);

        await using var session = await db.BeginAsync();
        var created = await repository.CreateAsync(session, input);
        await audit.RecordAsync(session, "create", "menu",
            $"adicionou '{created.Name}' ao cardápio ({AuditService.Money(created.PriceCents)})");
        await session.CommitAsync();
        return created;
    }

    public async Task<MenuItem?> UpdateAsync(Guid id, MenuItemInput input)
    {
        input = input.Normalized();
        var error = input.Validate();
        if (error is not null)
            throw new ValidationException(error);

        var before = await repository.GetByIdAsync(id);

        await using var session = await db.BeginAsync();
        var updated = await repository.UpdateAsync(session, id, input);
        if (updated is null)
            return null;

        var priceChange = before is not null && before.PriceCents != updated.PriceCents
            ? $" (preço {AuditService.Money(before.PriceCents)} → {AuditService.Money(updated.PriceCents)})"
            : "";
        await audit.RecordAsync(session, "update", "menu", $"atualizou '{updated.Name}' no cardápio{priceChange}");
        await session.CommitAsync();
        return updated;
    }

    public async Task<bool> RemoveAsync(Guid id)
    {
        await using var session = await db.BeginAsync();
        var removed = await repository.DeactivateAsync(session, id);
        if (removed is null)
            return false;

        await audit.RecordAsync(session, "delete", "menu", $"removeu '{removed.Name}' do cardápio");
        await session.CommitAsync();
        return true;
    }

    public async Task<MenuItem?> SetPhotoAsync(Guid id, IFormFile file)
    {
        var error = photos.Validate(file);
        if (error is not null)
            throw new ValidationException(error);

        var item = await repository.GetByIdAsync(id);
        if (item is not { Active: true })
            return null;

        var url = await photos.SaveAsync(file);
        MenuItem? updated;
        try
        {
            await using var session = await db.BeginAsync();
            updated = await repository.UpdatePhotoAsync(session, id, url);
            if (updated is not null)
            {
                await audit.RecordAsync(session, "update", "menu", $"trocou a foto de '{item.Name}'");
                await session.CommitAsync();
            }
        }
        catch
        {
            photos.Delete(url);
            throw;
        }

        if (updated is null)
        {
            photos.Delete(url);
            return null;
        }

        photos.Delete(item.PhotoUrl);
        return updated;
    }

    public async Task<MenuItem?> RemovePhotoAsync(Guid id)
    {
        var item = await repository.GetByIdAsync(id);
        if (item is not { Active: true })
            return null;
        if (item.PhotoUrl is null)
            return item;

        await using var session = await db.BeginAsync();
        var updated = await repository.UpdatePhotoAsync(session, id, null);
        if (updated is null)
            return null;

        await audit.RecordAsync(session, "update", "menu", $"removeu a foto de '{item.Name}'");
        await session.CommitAsync();
        photos.Delete(item.PhotoUrl);
        return updated;
    }
}
