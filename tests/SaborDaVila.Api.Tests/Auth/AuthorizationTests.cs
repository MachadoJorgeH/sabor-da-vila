using System.Net;
using System.Net.Http.Json;
using SaborDaVila.Api.Orders;
using SaborDaVila.Api.Tests.Infrastructure;

namespace SaborDaVila.Api.Tests.Auth;

public class AuthorizationTests(ApiFactory factory) : IntegrationTest(factory)
{
    [Fact]
    public async Task Operator_cannot_read_the_audit_logs()
    {
        var operatorClient = await Factory.CreateClientAsAsync("operator");

        var response = await operatorClient.GetAsync("/api/logs");

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
    }

    [Fact]
    public async Task Admin_can_read_the_audit_logs()
    {
        var admin = await Factory.CreateClientAsAsync("admin");

        var response = await admin.GetAsync("/api/logs");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
    }

    [Fact]
    public async Task Operator_cannot_create_a_menu_item()
    {
        var operatorClient = await Factory.CreateClientAsAsync("operator");

        var response = await operatorClient.PostAsJsonAsync("/api/menu", new { name = "Pastel", priceCents = 900, category = "Lanches" });

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
    }

    [Fact]
    public async Task Operator_cannot_change_or_delete_a_menu_item()
    {
        var admin = await Factory.CreateClientAsAsync("admin");
        var burger = await admin.CreateMenuItemAsync();
        var operatorClient = await Factory.CreateClientAsAsync("operator");

        var update = await operatorClient.PutAsJsonAsync($"/api/menu/{burger.Id}", new { name = "X-Burguer", priceCents = 1, category = "Lanches" });
        var delete = await operatorClient.DeleteAsync($"/api/menu/{burger.Id}");

        Assert.Equal(HttpStatusCode.Forbidden, update.StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, delete.StatusCode);
    }

    [Fact]
    public async Task Operator_can_read_the_menu_and_take_orders()
    {
        var admin = await Factory.CreateClientAsAsync("admin");
        var burger = await admin.CreateMenuItemAsync();
        var operatorClient = await Factory.CreateClientAsAsync("operator");

        var menu = await operatorClient.GetAsync("/api/menu");
        var order = await operatorClient.CreateOrderAsync(ApiData.NewOrder((burger.Id, 1)));
        var advance = await operatorClient.PostAsJsonAsync($"/api/orders/{order.Id}/advance", new { expectedStatus = OrderStatus.Received });

        Assert.Equal(HttpStatusCode.OK, menu.StatusCode);
        Assert.Equal(HttpStatusCode.OK, advance.StatusCode);
    }

    [Fact]
    public async Task Orders_hub_rejects_connections_without_a_token()
    {
        var response = await Factory.CreateClient().PostAsync("/hubs/orders/negotiate?negotiateVersion=1", null);

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task Login_with_a_wrong_password_returns_401()
    {
        await Factory.CreateClientAsAsync("admin");

        var response = await Factory.CreateClient().PostAsJsonAsync("/api/auth/login", new { email = "ninguem@teste.local", password = "errada" });

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }
}
