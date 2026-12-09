using System.Security.Claims;
using SaborDaVila.Api.Common;

namespace SaborDaVila.Api.Orders;

public static class OrderEndpoints
{
    public static void MapOrderEndpoints(this WebApplication app)
    {
        var group = app.MapGroup("/api/orders").RequireAuthorization();

        group.MapGet("/", async (OrderService service, DateTime? since) =>
        {
            var from = since ?? BusinessDay.CurrentStartUtc();
            return Results.Ok(await service.ListAsync(from));
        });

        group.MapGet("/{id:guid}", async (Guid id, OrderService service) =>
        {
            var order = await service.GetByIdAsync(id)
                ?? throw new NotFoundException("order not found");
            return Results.Ok(order);
        });

        group.MapPost("/", async (OrderInput input, HttpRequest request, OrderService service) =>
        {
            var (order, created) = await service.CreateAsync(input, IdempotencyKey.From(request));
            return created
                ? Results.Created($"/api/orders/{order.Id}", order)
                : Results.Ok(order);
        });

        group.MapPost("/{id:guid}/advance", async (Guid id, AdvanceOrderInput input, OrderService service) =>
            Results.Ok(await service.AdvanceStatusAsync(id, input)));

        group.MapDelete("/{id:guid}", async (Guid id, ClaimsPrincipal user, OrderService service) =>
        {
            var removed = await service.RemoveAsync(id, canRemoveDelivered: user.IsInRole("admin"));
            if (!removed)
                throw new NotFoundException("order not found");
            return Results.NoContent();
        });
    }
}
