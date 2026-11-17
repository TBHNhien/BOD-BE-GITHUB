using Application.Interfaces.Services;

namespace Infrastructure.Services;

public class DateTimeService : IDateTimeService
{
    private static readonly TimeZoneInfo SeaTimeZone =
        TimeZoneInfo.FindSystemTimeZoneById("SE Asia Standard Time");

    public DateTime UtcNow => DateTime.UtcNow;

    public DateTimeOffset OffsetUtcNow => DateTimeOffset.UtcNow;

    public DateTime SeaNow =>
        TimeZoneInfo.ConvertTimeFromUtc(DateTime.UtcNow, SeaTimeZone);

    public DateTimeOffset OffsetSeaNow()
        => TimeZoneInfo.ConvertTime(DateTimeOffset.UtcNow, SeaTimeZone);

    public DateTime ConvertUtcToSea(DateTime utcDateTime)
        => TimeZoneInfo.ConvertTimeFromUtc(utcDateTime, SeaTimeZone);

    public (DateTime First, DateTime Last) GetCurrentMonthRange()
    {
        var now = SeaNow;
        var first = new DateTime(now.Year, now.Month, 1);
        var last = first.AddMonths(1).AddDays(-1);
        return (first, last);
    }

    public (DateTime Start, DateTime End) GetCurrentWeekRange()
    {
        var now = SeaNow;
        var start = now.AddDays(-(int)now.DayOfWeek + (int)DayOfWeek.Monday);
        var end = start.AddDays(6);
        return (start, end);
    }

    public (DateTime Prev, DateTime Current, DateTime Next) GetMonthTriplet()
    {
        var now = SeaNow;
        var current = new DateTime(now.Year, now.Month, 1);
        var prev = current.AddMonths(-1);
        var next = current.AddMonths(1);
        return (prev, current, next);
    }
}