namespace Application.Common.Extensions;

public static class DateTimeExtensions
{
    // ── Rounding ─────────────────────────────────────────────────────────
    private static DateTime RoundToTicks(this DateTime target, long ticks) =>
        new((target.Ticks + ticks / 2) / ticks * ticks, target.Kind);

    private static DateTime RoundUpToTicks(this DateTime target, long ticks) =>
        new((target.Ticks + ticks - 1) / ticks * ticks, target.Kind);

    private static DateTime RoundDownToTicks(this DateTime target, long ticks) =>
        new(target.Ticks / ticks * ticks, target.Kind);

    public static DateTime Round(this DateTime target, TimeSpan round) =>
        RoundToTicks(target, round.Ticks);

    public static DateTime RoundUp(this DateTime target, TimeSpan round) =>
        RoundUpToTicks(target, round.Ticks);

    public static DateTime RoundDown(this DateTime target, TimeSpan round) =>
        RoundDownToTicks(target, round.Ticks);

    public static DateTime RoundToMinutes(this DateTime target, int minutes = 1) =>
        RoundToTicks(target, minutes * TimeSpan.TicksPerMinute);

    public static DateTime RoundUpToMinutes(this DateTime target, int minutes = 1) =>
        RoundUpToTicks(target, minutes * TimeSpan.TicksPerMinute);

    public static DateTime RoundDownToMinutes(this DateTime target, int minutes = 1) =>
        RoundDownToTicks(target, minutes * TimeSpan.TicksPerMinute);

    public static DateTime RoundToHours(this DateTime target, int hours = 1) =>
        RoundToTicks(target, hours * TimeSpan.TicksPerHour);

    public static DateTime RoundUpToHours(this DateTime target, int hours = 1) =>
        RoundUpToTicks(target, hours * TimeSpan.TicksPerHour);

    public static DateTime RoundDownToHours(this DateTime target, int hours = 1) =>
        RoundDownToTicks(target, hours * TimeSpan.TicksPerHour);

    public static DateTime RoundToDays(this DateTime target, int days = 1) =>
        RoundToTicks(target, days * TimeSpan.TicksPerDay);

    public static DateTime RoundUpToDays(this DateTime target, int days = 1) =>
        RoundUpToTicks(target, days * TimeSpan.TicksPerDay);

    public static DateTime RoundDownToDays(this DateTime target, int days = 1) =>
        RoundDownToTicks(target, days * TimeSpan.TicksPerDay);

    // ── Boundary helpers ─────────────────────────────────────────────────
    public static DateTime StartOfDay(this DateTime value) =>
        new(value.Year, value.Month, value.Day, 0, 0, 0, value.Kind);

    public static DateTime EndOfDay(this DateTime value) =>
        new(value.Year, value.Month, value.Day, 23, 59, 59, value.Kind);

    // ── Formatting ───────────────────────────────────────────────────────
    /// <summary>dd/MM/yyyy</summary>
    public static string ToDateString(this DateTime value) =>
        value.ToString("dd/MM/yyyy");

    /// <summary>H:mm  (e.g. 9:05, 14:30)</summary>
    public static string ToTimeString(this DateTime value) =>
        value.ToString("H:mm");

    /// <summary>yyyyMMddHHmmssff — used for file names and log keys</summary>
    public static string ToTimestampString(this DateTime value) =>
        value.ToString("yyyyMMddHHmmssff");

    /// <summary>M (month number, no padding)</summary>
    public static string ToMonthString(this DateTime value) =>
        value.ToString("M");
}