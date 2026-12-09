using System.Net;
using System.Net.Http.Json;
using SaborDaVila.Api.Orders;
using SaborDaVila.Api.Sales;
using SaborDaVila.Api.Tests.Infrastructure;

namespace SaborDaVila.Api.Tests.Orders;

public class OrderLifecycleTests(ApiFactory factory) : IntegrationTest(factory)
{
    [Fact]
    public async Task Order_goes_through_every_status_and_becomes_a_sale_with_the_right_total()
    {
        var admin = await Factory.CreateClientAsAsync("admin");
        var burger = await admin.CreateMenuItemAsync("X-Burguer", 2500);
        var soda = await admin.CreateMenuItemAsync("Refrigerante", 700, "Bebidas");
        var order = await admin.CreateOrderAsync(ApiData.NewOrder((burger.Id, 2), (soda.Id, 3)));

        foreach (var expected in new[] { OrderStatus.Received, OrderStatus.Preparing, OrderStatus.Ready })
        {
            var response = await admin.PostAsJsonAsync($"/api/orders/{order.Id}/advance", new { expectedStatus = expected });
            Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        }

        Assert.Equal(OrderStatus.Delivered, (await admin.GetOrderAsync(order.Id)).Status);

        var sales = await admin.GetFromJsonAsync<List<Sale>>("/api/sales");
        var sale = Assert.Single(sales!);
        Assert.Equal(order.Id, sale.OrderId);
        Assert.Equal(2 * 2500 + 3 * 700, sale.TotalCents);
    }

    [Fact]
    public async Task Order_keeps_the_price_from_creation_time_when_the_menu_price_changes()
    {
        var admin = await Factory.CreateClientAsAsync("admin");
        var burger = await admin.CreateMenuItemAsync("X-Burguer", 2500);
        var order = await admin.CreateOrderAsync(ApiData.NewOrder((burger.Id, 1)));

        var update = await admin.PutAsJsonAsync($"/api/menu/{burger.Id}", new { name = "X-Burguer", priceCents = 3000, category = "Lanches" });
        update.EnsureSuccessStatusCode();

        var item = Assert.Single((await admin.GetOrderAsync(order.Id)).Items);
        Assert.Equal(2500, item.UnitPriceCents);
    }

    [Fact]
    public async Task Creating_an_order_with_an_unknown_menu_item_returns_400()
    {
        var admin = await Factory.CreateClientAsAsync("admin");

        var response = await admin.PostAsJsonAsync("/api/orders", ApiData.NewOrder((Guid.NewGuid(), 1)));

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task Creating_an_order_with_zero_quantity_returns_400()
    {
        var admin = await Factory.CreateClientAsAsync("admin");
        var burger = await admin.CreateMenuItemAsync();

        var response = await admin.PostAsJsonAsync("/api/orders", ApiData.NewOrder((burger.Id, 0)));

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task Advancing_a_delivered_order_returns_409_and_creates_no_extra_sale()
    {
        var admin = await Factory.CreateClientAsAsync("admin");
        var burger = await admin.CreateMenuItemAsync();
        var order = await admin.CreateOrderAsync(ApiData.NewOrder((burger.Id, 1)));
        foreach (var expected in new[] { OrderStatus.Received, OrderStatus.Preparing, OrderStatus.Ready })
            (await admin.PostAsJsonAsync($"/api/orders/{order.Id}/advance", new { expectedStatus = expected })).EnsureSuccessStatusCode();

        var response = await admin.PostAsJsonAsync($"/api/orders/{order.Id}/advance", new { expectedStatus = OrderStatus.Delivered });

        Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);
        Assert.Single((await admin.GetFromJsonAsync<List<Sale>>("/api/sales"))!);
    }
}
