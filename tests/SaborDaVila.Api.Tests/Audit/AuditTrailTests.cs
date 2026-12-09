using System.Net;
using System.Net.Http.Json;
using Npgsql;
using SaborDaVila.Api.Audit;
using SaborDaVila.Api.Expenses;
using SaborDaVila.Api.Orders;
using SaborDaVila.Api.Tests.Infrastructure;

namespace SaborDaVila.Api.Tests.Audit;

public class AuditTrailTests(ApiFactory factory) : IntegrationTest(factory)
{
    [Fact]
    public async Task Deleting_an_expense_logs_what_was_deleted_and_how_much_it_was()
    {
        var admin = await Factory.CreateClientAsAsync("admin");
        var created = await admin.PostAsJsonAsync("/api/expenses", new { description = "Compra de queijo", category = "Fornecedores", amountCents = 80000 });
        var expense = await created.Content.ReadFromJsonAsync<Expense>();

        (await admin.DeleteAsync($"/api/expenses/{expense!.Id}")).EnsureSuccessStatusCode();

        var entry = Assert.Single(await LogsAsync(admin), e => e is { Action: "delete", Entity: "expense" });
        Assert.Contains("Compra de queijo", entry.Description);
        Assert.Contains("R$ 800,00", entry.Description);
    }

    [Fact]
    public async Task Operator_can_delete_an_open_order_and_the_deletion_is_logged()
    {
        var admin = await Factory.CreateClientAsAsync("admin");
        var pizza = await admin.CreateMenuItemAsync("Calabresa", 5500, "Pizzas");
        var operatorClient = await Factory.CreateClientAsAsync("operator");
        var order = await operatorClient.CreateOrderAsync(ApiData.NewOrder((pizza.Id, 2)));

        var response = await operatorClient.DeleteAsync($"/api/orders/{order.Id}");

        Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);
        var entry = Assert.Single(await LogsAsync(admin), e => e is { Action: "delete", Entity: "order" });
        Assert.Contains("Mesa 1", entry.Description);
        Assert.Contains("2x Calabresa", entry.Description);
        Assert.Contains("R$ 110,00", entry.Description);
        Assert.StartsWith("operator-", entry.UserEmail);
    }

    [Fact]
    public async Task Only_admin_can_delete_a_delivered_order()
    {
        var admin = await Factory.CreateClientAsAsync("admin");
        var pizza = await admin.CreateMenuItemAsync("Calabresa", 5500, "Pizzas");
        var order = await admin.CreateOrderAsync(ApiData.NewOrder((pizza.Id, 1)));
        foreach (var expected in new[] { OrderStatus.Received, OrderStatus.Preparing, OrderStatus.Ready })
            (await admin.PostAsJsonAsync($"/api/orders/{order.Id}/advance", new { expectedStatus = expected })).EnsureSuccessStatusCode();
        var operatorClient = await Factory.CreateClientAsAsync("operator");

        var byOperator = await operatorClient.DeleteAsync($"/api/orders/{order.Id}");
        var byAdmin = await admin.DeleteAsync($"/api/orders/{order.Id}");

        Assert.Equal(HttpStatusCode.Forbidden, byOperator.StatusCode);
        Assert.Equal(HttpStatusCode.NoContent, byAdmin.StatusCode);
    }

    [Fact]
    public async Task Deleting_a_delivered_order_cancels_its_sale_and_logs_it()
    {
        var admin = await Factory.CreateClientAsAsync("admin");
        var pizza = await admin.CreateMenuItemAsync("Calabresa", 5500, "Pizzas");
        var order = await admin.CreateOrderAsync(ApiData.NewOrder((pizza.Id, 1)));
        foreach (var expected in new[] { OrderStatus.Received, OrderStatus.Preparing, OrderStatus.Ready })
            (await admin.PostAsJsonAsync($"/api/orders/{order.Id}/advance", new { expectedStatus = expected })).EnsureSuccessStatusCode();
        Assert.Equal(1L, await Factory.ScalarAsync<long>("SELECT COUNT(*) FROM sales"));

        (await admin.DeleteAsync($"/api/orders/{order.Id}")).EnsureSuccessStatusCode();

        Assert.Equal(0L, await Factory.ScalarAsync<long>("SELECT COUNT(*) FROM sales"));
        var entry = Assert.Single(await LogsAsync(admin), e => e is { Action: "delete", Entity: "order" });
        Assert.Contains("cancelou a venda de R$ 55,00", entry.Description);
    }

    [Fact]
    public async Task Menu_names_are_saved_without_surrounding_spaces()
    {
        var admin = await Factory.CreateClientAsAsync("admin");

        var item = await admin.CreateMenuItemAsync("  Pizza Bacon - Grande ", 5000, "Pizzas");

        Assert.Equal("Pizza Bacon - Grande", item.Name);
    }

    [Fact]
    public async Task Audit_log_rows_cannot_be_updated_or_deleted_directly()
    {
        var admin = await Factory.CreateClientAsAsync("admin");
        await admin.CreateMenuItemAsync();

        await Assert.ThrowsAsync<PostgresException>(() => Factory.ExecuteAsync("UPDATE audit_log SET description = 'apagado'"));
        await Assert.ThrowsAsync<PostgresException>(() => Factory.ExecuteAsync("DELETE FROM audit_log"));
        Assert.Equal(1L, await Factory.ScalarAsync<long>("SELECT COUNT(*) FROM audit_log"));
    }

    [Fact]
    public async Task Deleting_a_user_keeps_their_log_entries()
    {
        var admin = await Factory.CreateClientAsAsync("admin");
        var (operatorClient, operatorLogin) = await Factory.CreateUserAndClientAsync("operator");
        await operatorClient.PostAsJsonAsync("/api/inventory", new { name = "Farinha", quantity = 10, unit = "kg", costCents = 5000 });

        (await admin.DeleteAsync($"/api/users/{operatorLogin.User.Id}")).EnsureSuccessStatusCode();

        var entry = Assert.Single(await LogsAsync(admin), e => e is { Action: "create", Entity: "inventory" });
        Assert.Null(entry.UserId);
        Assert.Equal(operatorLogin.User.Email, entry.UserEmail);
    }

    [Fact]
    public async Task A_failed_change_writes_nothing_to_the_log()
    {
        var admin = await Factory.CreateClientAsAsync("admin");
        await admin.CreateMenuItemAsync("X-Burguer");
        var before = await Factory.ScalarAsync<long>("SELECT COUNT(*) FROM audit_log");

        var duplicate = await admin.PostAsJsonAsync("/api/menu", new { name = "X-Burguer", priceCents = 100, category = "Lanches" });

        Assert.Equal(HttpStatusCode.Conflict, duplicate.StatusCode);
        Assert.Equal(before, await Factory.ScalarAsync<long>("SELECT COUNT(*) FROM audit_log"));
    }

    private static async Task<List<AuditLogEntry>> LogsAsync(HttpClient admin) =>
        (await admin.GetFromJsonAsync<List<AuditLogEntry>>("/api/logs"))!;
}
