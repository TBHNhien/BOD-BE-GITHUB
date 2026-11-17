using System.Diagnostics.CodeAnalysis;
using System.Globalization;
using System.Text;

namespace Application.Common.Extensions;

public static class StringExtensions
{
    private static readonly CultureInfo DefaultCultureInfo = new("en-US");

    [SuppressMessage("ReSharper", "StringLiteralTypo")]
    private static readonly string[] VietnameseCharacterSigns =
    {
        "aAeEoOuUiIdDyY",
        "áàạảãâấầậẩẫăắằặẳẵ",
        "ÁÀẠẢÃÂẤẦẬẨẪĂẮẰẶẲẴ",
        "éèẹẻẽêếềệểễ",
        "ÉÈẸẺẼÊẾỀỆỂỄ",
        "óòọỏõôốồộổỗơớờợởỡ",
        "ÓÒỌỎÕÔỐỒỘỔỖƠỚỜỢỞỠ",
        "úùụủũưứừựửữ",
        "ÚÙỤỦŨƯỨỪỰỬỮ",
        "íìịỉĩ",
        "ÍÌỊỈĨ",
        "đ",
        "Đ",
        "ýỳỵỷỹ",
        "ÝỲỴỶỸ"
    };

    public static string CamelToPascalCase(this string str)
    {
        return str.CamelToPascalCase(DefaultCultureInfo);
    }

    public static string CamelToPascalCase(this string str, CultureInfo culture)
    {
        if (string.IsNullOrWhiteSpace(str)) return string.Empty;

        if (str.Length == 1) return str.ToUpper(culture);

        return char.ToUpper(str[0], culture) + str[1..];
    }

    public static string PascalToCamelCase(this string str)
    {
        return str.PascalToCamelCase(DefaultCultureInfo);
    }

    public static string PascalToCamelCase(this string str, CultureInfo culture)
    {
        if (string.IsNullOrWhiteSpace(str)) return string.Empty;

        if (str.Length == 1) return str.ToLower(culture);

        return char.ToLower(str[0], culture) + str[1..];
    }

    public static string SnakeToPascalCase(this string str)
    {
        return str.SnakeToPascalCase(DefaultCultureInfo);
    }

    public static string SnakeToPascalCase(this string str, CultureInfo culture)
    {
        if (string.IsNullOrWhiteSpace(str)) return string.Empty;

        var parts = str.Split('_', StringSplitOptions.RemoveEmptyEntries);
        var result = new StringBuilder();

        foreach (var part in parts)
            if (part.Length == 1)
            {
                result.Append(part.ToUpper(culture));
            }
            else
            {
                result.Append(char.ToUpper(part[0], culture));
                result.Append(part[1..].ToLower(culture));
            }

        return result.ToString();
    }

    public static bool ToBool(this string? str)
    {
        var strVal = str?.ToLower() ?? string.Empty;
        return strVal is "1" or "true" or "on";
    }

    public static string RemoveVietnameseCharacterSigns(this string? str)
    {
        if (string.IsNullOrWhiteSpace(str)) return string.Empty;

        var newStr = str;

        for (var i = 1; i < VietnameseCharacterSigns.Length; i++)
        for (var j = 0; j < VietnameseCharacterSigns[i].Length; j++)
            newStr = newStr.Replace(VietnameseCharacterSigns[i][j], VietnameseCharacterSigns[0][i - 1]);

        return newStr;
    }

    public static bool HasVietnameseTone(string text)
    {
        if (string.IsNullOrEmpty(text)) return false;

        var accentedChars = VietnameseCharacterSigns
            .Skip(1) 
            .SelectMany(s => s);

        return text.Any(c => accentedChars.Contains(c));
    }

    public static string ToCategoryCode(this string? text)
    {
        if (string.IsNullOrWhiteSpace(text)) return string.Empty;

        var raw = text.RemoveVietnameseCharacterSigns().Trim();
        var parts = raw.Split(new[] { ' ', '-', '_', '/' }, StringSplitOptions.RemoveEmptyEntries);

        var sb = new StringBuilder();

        foreach (var part in parts)
        {
            var clean = new string(part.Where(char.IsLetterOrDigit).ToArray());
            if (clean.Length == 0) continue;

            sb.Append(char.ToUpperInvariant(clean[0]));
            if (clean.Length > 1)
                sb.Append(clean[1..].ToLowerInvariant());
        }

        return sb.ToString();
    }
}