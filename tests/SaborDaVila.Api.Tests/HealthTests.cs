using System.Net;
using SaborDaVila.Api.Tests.Infrastructure;

namespace SaborDaVila.Api.Tests;

public class HealthTests(ApiFactory factory) : IntegrationTest(factory)
{
    [Fact]
    public async Task Health_endpoint_reaches_the_database()
    {
        var response = await Factory.CreateClient().GetAsync("/api/health");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
    }

    [Fact]
    public async Task Protected_endpoint_without_token_returns_401()
    {
        var response = await Factory.CreateClient().GetAsync("/api/orders");

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }
}
