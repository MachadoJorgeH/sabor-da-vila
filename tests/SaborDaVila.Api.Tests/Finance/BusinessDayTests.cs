using System.Net.Http.Json;
using SaborDaVila.Api.Common;
using SaborDaVila.Api.Finance;
using SaborDaVila.Api.Sales;
using SaborDaVila.Api.Tests.Infrastructure;

namespace SaborDaVila.Api.Tests.Finance;

public class BusinessDayTests(ApiFactory factory) : IntegrationTest(factory)
{
    [Theory]
    [InlineData("2026-12-10T03:30:00Z", "2026-12-09")]
    [InlineData("2026-12-10T12:00:00Z", "2026-12-10")]
    [InlineData("2026-12-11T03:30:00Z", "2026-12-10")]
    [InlineData("2026-12-11T07:59:00Z", "2026-12-10")]
    [InlineData("2026-12-11T08:00:00Z", "2026-12-11")]
    public void A_moment_belongs_to_the_business_day_that_ends_at_5am_in_Sao_Paulo(string utc, string expectedDay)
    {
        var moment = DateTime.Parse(utc, null, System.Globalization.DateTimeStyles.AdjustToUniversal);

        Assert.Equal(DateOnly.Parse(expectedDay), BusinessDay.Of(moment));
    }

    [Fact]
    public void The_business_day_starts_at_5am_in_Sao_Paulo()
    {
        Assert.Equal(new DateTime(2026, 12, 10, 8, 0, 0, DateTimeKind.Utc), BusinessDay.StartUtc(new DateOnly(2026, 12, 10)));
    }

    [Fact]
    public async Task A_pizza_sold_at_half_past_midnight_counts_for_the_previous_day()
    {
        var admin = await Factory.CreateClientAsAsync("admin");
        await PostSaleAsync(admin, 4000, new DateTime(2026, 12, 10, 23, 0, 0, DateTimeKind.Utc));
        await PostSaleAsync(admin, 5500, new DateTime(2026, 12, 11, 3, 30, 0, DateTimeKind.Utc));
        await PostSaleAsync(admin, 3000, new DateTime(2026, 12, 11, 9, 0, 0, DateTimeKind.Utc));

        var daily = await admin.GetFromJsonAsync<List<DailyRevenue>>("/api/finance/daily?from=2026-12-10&to=2026-12-11");

        Assert.Equal(9500, daily!.Single(d => d.Day == new DateOnly(2026, 12, 10)).RevenueCents);
        Assert.Equal(3000, daily.Single(d => d.Day == new DateOnly(2026, 12, 11)).RevenueCents);
    }

    private static async Task PostSaleAsync(HttpClient admin, long totalCents, DateTime createdAtUtc)
    {
        var response = await admin.PostAsJsonAsync("/api/sales",
            new SaleInput("Balcão", "hall", null, totalCents, createdAtUtc, [new SaleItemInput("Pizza", totalCents, 1)]));
        response.EnsureSuccessStatusCode();
    }
}
