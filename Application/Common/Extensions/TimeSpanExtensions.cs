using Application.Common.Localization;

namespace Application.Common.Extensions;

public static class TimeSpanExtensions
{
    public static string ToVietnameseDuration(this int seconds)
    {
        var duration = TimeSpan.FromSeconds(seconds);

        var parts = new List<string>();

        if (duration.Hours > 0)
            parts.Add(L.Get("TimeSpan_Hours", duration.Hours));

        if (duration.Minutes > 0)
            parts.Add(L.Get("TimeSpan_Minutes", duration.Minutes));

        if (duration.Seconds > 0 || parts.Count == 0)
            parts.Add(L.Get("TimeSpan_Seconds", duration.Seconds));

        return string.Join(" ", parts);
    }
}