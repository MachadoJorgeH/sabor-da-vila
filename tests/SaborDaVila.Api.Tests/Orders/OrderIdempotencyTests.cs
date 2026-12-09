using System.Net;
using System.Net.Http.Json;
using Npgsql;
using SaborDaVila.Api.Orders;
using SaborDaVila.Api.Sales;
using SaborDaVila.Api.Tests.Infrastructure;

namespace SaborDaVila.Api.Tests.Orders;

public class OrderIdempotencyTests(ApiFactory factory) : IntegrationTest(factory)
{
    [Fact]
    public async Task Double_click_on_advance_moves_the_order_only_one_step()
    {
        var admin = await Factory.CreateClientAsAsync("admin");
        var burger = await admin.CreateMenuItemAsync();
        var order = await admin.CreateOrderAsync(ApiData.NewOrder((burger.Id, 1)));

        var first = await admin.PostAsJsonAsync($"/api/orders/{order.Id}/advance", new { expectedStatus = OrderStatus.Received });
        var second = await admin.PostAsJsonAsync($"/api/orders/{order.Id}/advance", new { expectedStatus = OrderStatus.Received });

        Assert.Equal(HttpStatusCode.OK, first.StatusCode);
        Assert.Equal(HttpStatusCode.Conflict, second.StatusCode);
        Assert.Equal(OrderStatus.Preparing, (await admin.GetOrderAsync(order.Id)).Status);
    }

    [Fact]
    public async Task Concurrent_deliver_requests_create_a_single_sale_and_never_return_500()
    {
        var admin = await Factory.CreateClientAsAsync("admin");
        var burger = await admin.CreateMenuItemAsync();
        var order = await admin.CreateOrderAsync(ApiData.NewOrder((burger.Id, 1)));
        foreach (var expected in new[] { OrderStatus.Received, OrderStatus.Preparing })
            (await admin.PostAsJsonAsync($"/api/orders/{order.Id}/advance", new { expectedStatus = expected })).EnsureSuccessStatusCode();

        var responses = await Task.WhenAll(Enumerable.Range(0, 5).Select(_ =>
            admin.PostAsJsonAsync($"/api/orders/{order.Id}/advance", new { expectedStatus = OrderStatus.Ready })));

        var statuses = responses.Select(r => r.StatusCode).ToList();
        Assert.Single(statuses, s => s == HttpStatusCode.OK);
        Assert.All(statuses.Where(s => s != HttpStatusCode.OK), s => Assert.Equal(HttpStatusCode.Conflict, s));
        Assert.Single((await admin.GetFromJsonAsync<List<Sale>>("/api/sales"))!);
    }

    [Fact]
    public async Task Retrying_order_creation_with_the_same_idempotency_key_returns_the_same_order()
    {
        var admin = await Factory.CreateClientAsAsync("admin");
        var burger = await admin.CreateMenuItemAsync();
        var input = ApiData.NewOrder((burger.Id, 1));
        var key = Guid.NewGuid().ToString();

        var first = await PostOrderWithKeyAsync(admin, input, key);
        var retry = await PostOrderWithKeyAsync(admin, input, key);

        var firstOrder = await first.Content.ReadFromJsonAsync<Order>();
        var retryOrder = await retry.Content.ReadFromJsonAsync<Order>();
        Assert.True(first.IsSuccessStatusCode);
        Assert.True(retry.IsSuccessStatusCode);
        Assert.Equal(firstOrder!.Id, retryOrder!.Id);
        Assert.Equal(1, await CountAsync("orders"));
    }

    [Fact]
    public async Task Concurrent_order_creation_with_the_same_idempotency_key_creates_one_order()
    {
        var admin = await Factory.CreateClientAsAsync("admin");
        var burger = await admin.CreateMenuItemAsync();
        var input = ApiData.NewOrder((burger.Id, 1));
        var key = Guid.NewGuid().ToString();

        var responses = await Task.WhenAll(Enumerable.Range(0, 5).Select(_ => PostOrderWithKeyAsync(admin, input, key)));

        Assert.All(responses, r => Assert.True(r.IsSuccessStatusCode, $"got {(int)r.StatusCode}"));
        Assert.Equal(1, await CountAsync("orders"));
    }

    [Fact]
    public async Task Different_idempotency_keys_create_different_orders()
    {
        var admin = await Factory.CreateClientAsAsync("admin");
        var burger = await admin.CreateMenuItemAsync();
        var input = ApiData.NewOrder((burger.Id, 1));

        (await PostOrderWithKeyAsync(admin, input, Guid.NewGuid().ToString())).EnsureSuccessStatusCode();
        (await PostOrderWithKeyAsync(admin, input, Guid.NewGuid().ToString())).EnsureSuccessStatusCode();

        Assert.Equal(2, await CountAsync("orders"));
    }

    [Fact]
    public async Task Retrying_a_manual_sale_with_the_same_idempotency_key_records_it_once()
    {
        var admin = await Factory.CreateClientAsAsync("admin");
        var input = new SaleInput("Balcão", "hall", null, 2500, null, [new SaleItemInput("X-Burguer", 2500, 1)]);
        var key = Guid.NewGuid().ToString();

        for (var attempt = 0; attempt < 2; attempt++)
        {
            using var request = new HttpRequestMessage(HttpMethod.Post, "/api/sales") { Content = JsonContent.Create(input) };
            request.Headers.Add("Idempotency-Key", key);
            (await admin.SendAsync(request)).EnsureSuccessStatusCode();
        }

        Assert.Equal(1, await CountAsync("sales"));
    }

    private static async Task<HttpResponseMessage> PostOrderWithKeyAsync(HttpClient client, OrderInput input, string key)
    {
        using var request = new HttpRequestMessage(HttpMethod.Post, "/api/orders") { Content = JsonContent.Create(input) };
        request.Headers.Add("Idempotency-Key", key);
        return await client.SendAsync(request);
    }

    private async Task<long> CountAsync(string table)
    {
        await using var conn = new NpgsqlConnection(Factory.ConnectionString);
        await conn.OpenAsync();
        await using var command = new NpgsqlCommand($"SELECT COUNT(*) FROM {table}", conn);
        return (long)(await command.ExecuteScalarAsync())!;
    }
}
