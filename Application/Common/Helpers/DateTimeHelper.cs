using System.Globalization;

namespace Application.Common.Helpers;

public class DateTimeHelper
{
    // ── Parsing ──────────────────────────────────────────────────────────
    /// <summary>
    /// Parses a date string in "yyyy-MM-dd" or "yyyy-MM" format.
    /// isStart = true  → start of range (00:00 on that day / first day of month)
    /// isStart = false → end of range (exclusive: next day / next month)
    /// </summary>
    public static DateTime? ParseDate(string? dateStr, bool isStart)
    {
        if (string.IsNullOrWhiteSpace(dateStr)) return null;
        dateStr = dateStr.Trim();

        if (dateStr.Length == 10 &&
            DateTime.TryParseExact(dateStr, "yyyy-MM-dd", null, DateTimeStyles.None, out var date))
        {
            return isStart ? date.Date : date.Date.AddDays(1);
        }

        if (dateStr.Length == 7 &&
            DateTime.TryParseExact(dateStr, "yyyy-MM", null, DateTimeStyles.None, out var month))
        {
            var first = new DateTime(month.Year, month.Month, 1);
            return isStart ? first : first.AddMonths(1);
        }

        return null;
    }

    // ── Conversion ───────────────────────────────────────────────────────
    /// <summary>Unix timestamp (seconds) → UTC DateTime</summary>
    public static DateTime FromUnixSeconds(long unixSeconds) =>
        DateTimeOffset.FromUnixTimeSeconds(unixSeconds).UtcDateTime;

    /// <summary>Unix timestamp (milliseconds) → UTC DateTime</summary>
    public static DateTime FromUnixMilliseconds(long unixMs) =>
        DateTimeOffset.FromUnixTimeMilliseconds(unixMs).UtcDateTime;

    // ── Cron ─────────────────────────────────────────────────────────────
    /// <summary>
    /// Builds a 5-field cron expression from a DateTime.
    /// Note: cron runs in the server's local timezone — pass the correct timezone.
    /// </summary>
    public static string ToCronExpression(DateTime dateTime)
    {
        int dow = (int)dateTime.DayOfWeek;
        if (dow == 0) dow = 7; // cron: Sunday = 7
        return $"{dateTime.Minute} {dateTime.Hour} {dateTime.Day} {dateTime.Month} {dow}";
    }
}