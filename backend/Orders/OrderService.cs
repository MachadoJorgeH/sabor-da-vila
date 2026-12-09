using Microsoft.AspNetCore.SignalR;
using SaborDaVila.Api.Audit;
using SaborDaVila.Api.Common;
using SaborDaVila.Api.Database;
using SaborDaVila.Api.Menu;

namespace SaborDaVila.Api.Orders;

public class OrderService(
    OrderRepository repository,
    MenuRepository menuRepository,
    DbSessionFactory db,
    AuditService audit,
    IHubContext<OrdersHub> hub)
{
    public async Task<(Order Order, bool Created)> CreateAsync(OrderInput input, string? idempotencyKey)
    {
        var error = input.Validate();
        if (error is not null)
            throw new ValidationException(error);

        if (idempotencyKey is not null && await repository.GetByIdempotencyKeyAsync(idempotencyKey) is { } existing)
            return (existing, false);

        var itemsToCreate = new List<OrderItemToCreate>();
        foreach (var itemInput in input.Items)
        {
            var menuItem = await menuRepository.GetByIdAsync(itemInput.MenuItemId);
            if (menuItem is null || !menuItem.Active)
                throw new ValidationException($"menu item not available: {itemInput.MenuItemId}");

            itemsToCreate.Add(new OrderItemToCreate(
                menuItem.Id,
                menuItem.Name,
                menuItem.PriceCents,
                itemInput.Quantity));
        }

        var order = await repository.CreateAsync(
            input.TableLabel, input.Origin, input.Note, itemsToCreate, idempotencyKey);

        if (order is not null)
        {
            await NotifyAsync();
            return (order, true);
        }

        var winner = await repository.GetByIdempotencyKeyAsync(idempotencyKey!)
            ?? throw new ConflictException("order with this idempotency key was not found");
        return (winner, false);
    }

    public Task<Order?> GetByIdAsync(Guid id) => repository.GetByIdAsync(id);

    public async Task<Order> AdvanceStatusAsync(Guid id, AdvanceOrderInput input)
    {
        if (!OrderStatus.IsValid(input.ExpectedStatus))
            throw new ValidationException("invalid expectedStatus");

        var nextStatus = OrderStatus.Next(input.ExpectedStatus)
            ?? throw new ConflictException("order is already delivered");

        var advanced = await repository.AdvanceStatusAsync(id, input.ExpectedStatus, nextStatus);
        if (!advanced)
        {
            var current = await repository.GetByIdAsync(id) ?? throw new NotFoundException("order not found");
            throw new ConflictException($"order status is '{current.Status}', expected '{input.ExpectedStatus}'");
        }

        await NotifyAsync();
        return await repository.GetByIdAsync(id) ?? throw new NotFoundException("order not found");
    }

    public Task<IReadOnlyList<Order>> ListAsync(DateTime since) => repository.ListAsync(since);

    public async Task<bool> RemoveAsync(Guid id, bool canRemoveDelivered)
    {
        await using var session = await db.BeginAsync();
        var order = await repository.GetForUpdateAsync(session, id);
        if (order is null)
            return false;

        if (order.Status == OrderStatus.Delivered && !canRemoveDelivered)
            throw new ForbiddenException("only admins can delete delivered orders");

        var cancelledSaleCents = await repository.DeleteSaleOfOrderAsync(session, id);
        await repository.DeleteAsync(session, id);

        var saleNote = cancelledSaleCents is { } cents ? $" e cancelou a venda de {AuditService.Money(cents)}" : "";
        await audit.RecordAsync(session, "delete", "order", $"excluiu o pedido {Describe(order)}{saleNote}");
        await session.CommitAsync();

        await NotifyAsync();
        return true;
    }

    private static string Describe(Order order)
    {
        var items = string.Join(", ", order.Items.Select(i => $"{i.Quantity}x {i.Name.Trim()}"));
        var total = order.Items.Sum(i => i.UnitPriceCents * i.Quantity);
        return $"da '{order.TableLabel}' ({StatusLabel(order.Status)}): {items}, total {AuditService.Money(total)}";
    }

    private static string StatusLabel(string status) => status switch
    {
        OrderStatus.Received => "recebido",
        OrderStatus.Preparing => "em preparo",
        OrderStatus.Ready => "pronto",
        OrderStatus.Delivered => "entregue",
        _ => status
    };

    private Task NotifyAsync() => hub.Clients.All.SendAsync("OrdersChanged");
}
