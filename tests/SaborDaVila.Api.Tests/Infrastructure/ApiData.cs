using System.Net.Http.Json;
using SaborDaVila.Api.Menu;
using SaborDaVila.Api.Orders;

namespace SaborDaVila.Api.Tests.Infrastructure;

public static class ApiData
{
    public static async Task<MenuItem> CreateMenuItemAsync(
        this HttpClient admin, string name = "X-Burguer", long priceCents = 2500, string category = "Lanches")
    {
        var response = await admin.PostAsJsonAsync("/api/menu", new MenuItemInput(name, priceCents, category));
        response.EnsureSuccessStatusCode();
        return (await response.Content.ReadFromJsonAsync<MenuItem>())!;
    }

    public static OrderInput NewOrder(params (Guid MenuItemId, int Quantity)[] items) =>
        new("Mesa 1", "hall", null, items.Select(i => new OrderItemInput(i.MenuItemId, i.Quantity)).ToList());

    public static async Task<Order> CreateOrderAsync(this HttpClient client, OrderInput input)
    {
        var response = await client.PostAsJsonAsync("/api/orders", input);
        response.EnsureSuccessStatusCode();
        return (await response.Content.ReadFromJsonAsync<Order>())!;
    }

    public static async Task<Order> GetOrderAsync(this HttpClient client, Guid id) =>
        (await client.GetFromJsonAsync<Order>($"/api/orders/{id}"))!;
}
