using System.Globalization;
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

    public static string GetVi(string key)
    {
        var currentCulture = CultureInfo.CurrentCulture;
        var currentUiCulture = CultureInfo.CurrentUICulture;

        try
        {
            var viCulture = CultureInfo.GetCultureInfo("vi");
            CultureInfo.CurrentCulture = viCulture;
            CultureInfo.CurrentUICulture = viCulture;

            return _localizer?[key] ?? key;
        }
        finally
        {
            CultureInfo.CurrentCulture = currentCulture;
            CultureInfo.CurrentUICulture = currentUiCulture;
        }
    }
}
