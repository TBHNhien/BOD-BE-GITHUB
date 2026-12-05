using Microsoft.Extensions.Localization;

namespace Application.Common.Localization;

public static class L
{
    private static IStringLocalizer _localizer = null!;

    public static void SetLocalizer(IStringLocalizer localizer)
    {
        _localizer = localizer;
    }

    public static string Get(string key)
    {
        return _localizer?[key] ?? key;
    }

    public static string Get(string key, params object[] arguments)
    {
        return _localizer?[key, arguments] ?? key;
    }
}
