namespace SaborDaVila.Api.Common;

public static class BusinessDay
{
    public const string TimeZoneId = "America/Sao_Paulo";
    public const int CutoffHour = 5;

    public static readonly TimeZoneInfo TimeZone = ResolveTimeZone();

    public static DateOnly Of(DateTime utc)
    {
        var local = TimeZoneInfo.ConvertTimeFromUtc(DateTime.SpecifyKind(utc, DateTimeKind.Utc), TimeZone);
        return DateOnly.FromDateTime(local.AddHours(-CutoffHour));
    }

    public static DateTime StartUtc(DateOnly day) =>
        TimeZoneInfo.ConvertTimeToUtc(day.ToDateTime(new TimeOnly(CutoffHour, 0)), TimeZone);

    public static DateTime CurrentStartUtc() => StartUtc(Of(DateTime.UtcNow));

    private static TimeZoneInfo ResolveTimeZone()
    {
        try
        {
            return TimeZoneInfo.FindSystemTimeZoneById(TimeZoneId);
        }
        catch (TimeZoneNotFoundException)
        {
            return TimeZoneInfo.CreateCustomTimeZone(TimeZoneId, TimeSpan.FromHours(-3), "Brasília", "Brasília");
        }
    }
}
