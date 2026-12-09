using SaborDaVila.Api.Common;

namespace SaborDaVila.Api.Finance;

public static class FinanceEndpoints
{
    public static void MapFinanceEndpoints(this WebApplication app)
    {
        var group = app.MapGroup("/api/finance").RequireAuthorization("Admin");

        group.MapGet("/summary", async (FinanceService service, DateTime? from, DateTime? to) =>
        {
            var (f, t) = DefaultRange(from, to);
            return Results.Ok(await service.GetSummaryAsync(f, t));
        });

        group.MapGet("/by-channel", async (FinanceService service, DateTime? from, DateTime? to) =>
        {
            var (f, t) = DefaultRange(from, to);
            return Results.Ok(await service.GetByChannelAsync(f, t));
        });

        group.MapGet("/daily", async (FinanceService service, DateOnly from, DateOnly to) =>
            Results.Ok(await service.GetDailyAsync(from, to)));
    }

    private static (DateTime From, DateTime To) DefaultRange(DateTime? from, DateTime? to)
    {
        var toUtc = to is null ? DateTime.UtcNow : AsUtc(to.Value);
        var fromUtc = from is null ? BusinessDay.CurrentStartUtc().AddDays(-30) : AsUtc(from.Value);
        return (fromUtc, toUtc);
    }

    private static DateTime AsUtc(DateTime value) =>
        DateTime.SpecifyKind(value, DateTimeKind.Utc);
}