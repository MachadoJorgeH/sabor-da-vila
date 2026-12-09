using System.Net;
using System.Net.Http.Json;
using Microsoft.AspNetCore.Hosting;
using SaborDaVila.Api.Sales;
using SaborDaVila.Api.Tests.Infrastructure;

namespace SaborDaVila.Api.Tests.Auth;

public class AccountSafetyTests(ApiFactory factory) : IntegrationTest(factory)
{
    [Fact]
    public async Task The_last_admin_cannot_demote_themselves()
    {
        var (admin, login) = await Factory.CreateUserAndClientAsync("admin");

        var response = await admin.PutAsJsonAsync($"/api/users/{login.User.Id}", new { name = "Dono", role = "operator" });

        Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);
    }

    [Fact]
    public async Task An_admin_can_be_demoted_when_another_admin_exists()
    {
        var admin = await Factory.CreateClientAsAsync("admin");
        var (_, other) = await Factory.CreateUserAndClientAsync("admin");

        var response = await admin.PutAsJsonAsync($"/api/users/{other.User.Id}", new { name = "Gerente", role = "operator" });

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
    }

    [Fact]
    public async Task A_deleted_user_loses_access_immediately()
    {
        var admin = await Factory.CreateClientAsAsync("admin");
        var (operatorClient, operatorLogin) = await Factory.CreateUserAndClientAsync("operator");

        (await admin.DeleteAsync($"/api/users/{operatorLogin.User.Id}")).EnsureSuccessStatusCode();

        Assert.Equal(HttpStatusCode.Unauthorized, (await operatorClient.GetAsync("/api/menu")).StatusCode);
    }

    [Fact]
    public async Task A_demoted_admin_must_log_in_again()
    {
        var admin = await Factory.CreateClientAsAsync("admin");
        var (otherClient, other) = await Factory.CreateUserAndClientAsync("admin");

        (await admin.PutAsJsonAsync($"/api/users/{other.User.Id}", new { name = "Gerente", role = "operator" })).EnsureSuccessStatusCode();

        Assert.Equal(HttpStatusCode.Unauthorized, (await otherClient.GetAsync("/api/finance/summary")).StatusCode);
    }

    [Fact]
    public async Task Login_ignores_email_case_and_surrounding_spaces()
    {
        await Factory.CreateUserAsync("Joao.Silva@Teste.Local", "operator");

        var response = await Factory.CreateClient().PostAsJsonAsync("/api/auth/login",
            new { email = "  joao.silva@teste.local ", password = ApiFactory.Password });

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
    }

    [Fact]
    public async Task Two_accounts_cannot_differ_only_by_email_case()
    {
        var admin = await Factory.CreateClientAsAsync("admin");
        await Factory.CreateUserAsync("maria@teste.local", "operator");

        var response = await admin.PostAsJsonAsync("/api/users",
            new { email = "MARIA@teste.local", password = "outra-senha", name = "Maria 2", role = "operator" });

        Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);
    }

    [Fact]
    public async Task Login_is_rate_limited_per_client()
    {
        using var limited = Factory.WithWebHostBuilder(b => b.UseSetting("RateLimiting:LoginPermitLimit", "3"));
        var client = limited.CreateClient();

        var statuses = new List<HttpStatusCode>();
        for (var attempt = 0; attempt < 4; attempt++)
        {
            var response = await client.PostAsJsonAsync("/api/auth/login", new { email = "x@teste.local", password = "errada" });
            statuses.Add(response.StatusCode);
        }

        Assert.Equal([HttpStatusCode.Unauthorized, HttpStatusCode.Unauthorized, HttpStatusCode.Unauthorized, HttpStatusCode.TooManyRequests], statuses);
    }

    [Fact]
    public async Task A_manual_sale_with_zero_quantity_returns_400_not_500()
    {
        var admin = await Factory.CreateClientAsAsync("admin");

        var response = await admin.PostAsJsonAsync("/api/sales",
            new SaleInput("Balcão", "hall", null, 0, null, [new SaleItemInput("X-Burguer", 2500, 0)]));

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }
}
