using System.Net;
using System.Net.Http.Json;
using SaborDaVila.Api.Expenses;
using SaborDaVila.Api.Inventory;
using SaborDaVila.Api.Tests.Infrastructure;

namespace SaborDaVila.Api.Tests.Auth;

public class PermissionMatrixTests(ApiFactory factory) : IntegrationTest(factory)
{
    [Fact]
    public async Task Operator_can_add_and_update_inventory_but_not_delete_it()
    {
        var operatorClient = await Factory.CreateClientAsAsync("operator");

        var created = await operatorClient.PostAsJsonAsync("/api/inventory", new { name = "Farinha", quantity = 10, unit = "kg", costCents = 5000 });
        var item = await created.Content.ReadFromJsonAsync<InventoryItem>();
        var updated = await operatorClient.PutAsJsonAsync($"/api/inventory/{item!.Id}", new { name = "Farinha", quantity = 8, unit = "kg", costCents = 5000 });
        var deleted = await operatorClient.DeleteAsync($"/api/inventory/{item.Id}");

        Assert.Equal(HttpStatusCode.Created, created.StatusCode);
        Assert.Equal(HttpStatusCode.OK, updated.StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, deleted.StatusCode);
    }

    [Fact]
    public async Task Operator_can_add_an_expense_but_not_change_or_delete_it()
    {
        var operatorClient = await Factory.CreateClientAsAsync("operator");

        var created = await operatorClient.PostAsJsonAsync("/api/expenses", new { description = "Gás", category = "Contas", amountCents = 12000 });
        var expense = await created.Content.ReadFromJsonAsync<Expense>();
        var updated = await operatorClient.PutAsJsonAsync($"/api/expenses/{expense!.Id}", new { description = "Gás", category = "Contas", amountCents = 1 });
        var deleted = await operatorClient.DeleteAsync($"/api/expenses/{expense.Id}");

        Assert.Equal(HttpStatusCode.Created, created.StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, updated.StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, deleted.StatusCode);
    }

    [Fact]
    public async Task Operator_cannot_reach_finance_or_users()
    {
        var operatorClient = await Factory.CreateClientAsAsync("operator");

        Assert.Equal(HttpStatusCode.Forbidden, (await operatorClient.GetAsync("/api/finance/summary")).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await operatorClient.GetAsync("/api/users")).StatusCode);
    }

    [Fact]
    public async Task Orders_hub_accepts_a_valid_token_in_the_query_string()
    {
        var (_, login) = await Factory.CreateUserAndClientAsync("operator");

        var response = await Factory.CreateClient()
            .PostAsync($"/hubs/orders/negotiate?negotiateVersion=1&access_token={login.Token}", null);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
    }
}
