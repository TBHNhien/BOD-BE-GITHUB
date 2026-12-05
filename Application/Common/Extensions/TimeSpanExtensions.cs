namespace Application.Common.Extensions;

public static class TimeSpanExtensions
{
    public static string ToVietnameseDuration(this int seconds)
    {
        var duration = TimeSpan.FromSeconds(seconds);

        var parts = new List<string>();

        if (duration.Hours > 0)
            parts.Add($"{duration.Hours} giờ");

        if (duration.Minutes > 0)
            parts.Add($"{duration.Minutes} phút");

        if (duration.Seconds > 0 || parts.Count == 0)
            parts.Add($"{duration.Seconds} giây");

        return string.Join(" ", parts);
    }
}