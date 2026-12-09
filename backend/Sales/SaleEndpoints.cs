using SaborDaVila.Api.Common;

namespace SaborDaVila.Api.Sales;

public static class SaleEndpoints
{
    public static void MapSaleEndpoints(this WebApplication app)
    {
        var group = app.MapGroup("/api/sales").RequireAuthorization();

        group.MapGet("/", async (SaleService service, DateTime? from, DateTime? to) =>
        {
            var toUtc = DateTime.SpecifyKind(to ?? DateTime.UtcNow, DateTimeKind.Utc);
            var fromUtc = DateTime.SpecifyKind(from ?? BusinessDay.CurrentStartUtc().AddDays(-1), DateTimeKind.Utc);
            return Results.Ok(await service.ListAsync(fromUtc, toUtc));
        });

        group.MapPost("/", async (SaleInput input, HttpRequest request, SaleService service) =>
        {
            var (sale, created) = await service.CreateAsync(input, IdempotencyKey.From(request));
            return created
                ? Results.Created($"/api/sales/{sale.Id}", sale)
                : Results.Ok(sale);
        }).RequireAuthorization("Admin");
    }
}
