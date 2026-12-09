using System.Net.Http.Json;
using Npgsql;
using SaborDaVila.Api.Orders;
using SaborDaVila.Api.Tests.Infrastructure;

namespace SaborDaVila.Api.Tests.Orders;

public class OrderListingTests(ApiFactory factory) : IntegrationTest(factory)
{
    private static readonly TimeZoneInfo SaoPaulo = TimeZoneInfo.FindSystemTimeZoneById("America/Sao_Paulo");

    [Fact]
    public async Task Open_order_placed_before_midnight_still_shows_in_the_list_after_midnight()
    {
        var admin = await Factory.CreateClientAsAsync("admin");
        var pizza = await admin.CreateMenuItemAsync("Calabresa", 5500, "Pizzas");
        var order = await admin.CreateOrderAsync(ApiData.NewOrder((pizza.Id, 1)));
        await MoveCreatedAtAsync(order.Id, StartOfTodayUtc().AddMinutes(-10));

        var orders = await admin.GetFromJsonAsync<List<Order>>($"/api/orders?since={Iso(StartOfTodayUtc())}");

        Assert.Contains(orders!, o => o.Id == order.Id);
    }

    [Fact]
    public async Task Delivered_order_from_yesterday_is_not_listed_today()
    {
        var admin = await Factory.CreateClientAsAsync("admin");
        var pizza = await admin.CreateMenuItemAsync("Calabresa", 5500, "Pizzas");
        var order = await admin.CreateOrderAsync(ApiData.NewOrder((pizza.Id, 1)));
        foreach (var expected in new[] { OrderStatus.Received, OrderStatus.Preparing, OrderStatus.Ready })
            (await admin.PostAsJsonAsync($"/api/orders/{order.Id}/advance", new { expectedStatus = expected })).EnsureSuccessStatusCode();
        await MoveCreatedAtAsync(order.Id, StartOfTodayUtc().AddHours(-3));

        var orders = await admin.GetFromJsonAsync<List<Order>>($"/api/orders?since={Iso(StartOfTodayUtc())}");

        Assert.DoesNotContain(orders!, o => o.Id == order.Id);
    }

    private static DateTime StartOfTodayUtc()
    {
        var localNow = TimeZoneInfo.ConvertTimeFromUtc(DateTime.UtcNow, SaoPaulo);
        return TimeZoneInfo.ConvertTimeToUtc(localNow.Date, SaoPaulo);
    }

    private static string Iso(DateTime utc) => Uri.EscapeDataString(utc.ToString("O"));

    private async Task MoveCreatedAtAsync(Guid orderId, DateTime createdAtUtc)
    {
        await using var conn = new NpgsqlConnection(Factory.ConnectionString);
        await conn.OpenAsync();
        await using var command = new NpgsqlCommand("UPDATE orders SET created_at = @At WHERE id = @Id", conn);
        command.Parameters.AddWithValue("At", createdAtUtc);
        command.Parameters.AddWithValue("Id", orderId);
        await command.ExecuteNonQueryAsync();
    }
}
