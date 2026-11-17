using System.Globalization;
using System.Linq.Expressions;
using System.Text;
using System.Text.RegularExpressions;
using Application.Common.Extensions;

namespace Application.Common.Helpers;

public static class SearchNormalizer
{
    private const string VietnameseLetters = "àáảãạăằắẳẵặâầấẩẫậđèéẻẽẹêềếểễệìíỉĩịòóỏõọôồốổỗộơờớởỡợùúủũụưừứửữựỳýỷỹỵ";
    // Explicitly exclude Vietnamese letters and combining marks from separators,
    // including on PostgreSQL locales that classify them as non-word characters.
    private static readonly string VietnameseSeparatorPattern =
        @"(?:_|[^\w" + VietnameseLetters + VietnameseLetters.ToUpperInvariant() + "\u0300-\u036f])+";

    public readonly record struct WordBoundaryLikePattern(
        string Token,
        string PrefixPattern,
        string InfixPattern,
        string SuffixPattern);

    public static bool HasDiacritics(string? input)
    {
        if (string.IsNullOrWhiteSpace(input))
            return false;

        var normalized = input.Normalize(NormalizationForm.FormD);
        foreach (var ch in normalized)
        {
            var category = CharUnicodeInfo.GetUnicodeCategory(ch);
            if (category == UnicodeCategory.NonSpacingMark)
                return true;

            if (ch is 'đ' or 'Đ')
                return true;
        }

        return false;
    }

    public static string Normalize(string? input)
    {
        if (string.IsNullOrWhiteSpace(input))
            return string.Empty;

        var normalized = input.Trim().ToLowerInvariant().Normalize(NormalizationForm.FormD);
        var sb = new StringBuilder(normalized.Length);
        var previousWasSeparator = false;

        foreach (var ch in normalized)
        {
            var category = CharUnicodeInfo.GetUnicodeCategory(ch);
            if (category == UnicodeCategory.NonSpacingMark)
                continue;

            var normalizedChar = ch == 'đ' ? 'd' : ch;

            if (char.IsLetterOrDigit(normalizedChar))
            {
                sb.Append(normalizedChar);
                previousWasSeparator = false;
                continue;
            }

            if (!previousWasSeparator)
            {
                sb.Append(' ');
                previousWasSeparator = true;
            }
        }

        return sb.ToString()
            .Normalize(NormalizationForm.FormC)
            .Trim();
    }

    public static string NormalizeAccentuated(string? input)
    {
        if (string.IsNullOrWhiteSpace(input))
            return string.Empty;

        var normalized = input.Trim().ToLowerInvariant();
        var sb = new StringBuilder(normalized.Length);
        var previousWasSeparator = false;

        foreach (var ch in normalized)
        {
            var normalizedChar = ch switch
            {
                'đ' => 'd',
                'Đ' => 'd',
                _ => ch
            };

            if (char.IsLetterOrDigit(normalizedChar))
            {
                sb.Append(normalizedChar);
                previousWasSeparator = false;
                continue;
            }

            if (!previousWasSeparator)
            {
                sb.Append(' ');
                previousWasSeparator = true;
            }
        }

        return sb.ToString()
            .Normalize(NormalizationForm.FormC)
            .Trim();
    }

    public static string NormalizeName(string name)
        => Normalize(name);

    public static string NormalizeNameAccentuated(string name)
        => NormalizeAccentuated(name);

    public static void BuildProductSearchFields(
        string name,
        out string nameSearchNormalized,
        out string searchNormalized,
        out string nameSearchAccentuated)
    {
        nameSearchNormalized = NormalizeName(name);
        nameSearchAccentuated = NormalizeNameAccentuated(name);
        searchNormalized = nameSearchNormalized;
    }

    public static IReadOnlyList<string> ExtractTokens(string? input)
    {
        var normalized = Normalize(input);
        if (string.IsNullOrEmpty(normalized))
            return Array.Empty<string>();

        return normalized.Split(' ', StringSplitOptions.RemoveEmptyEntries);
    }

    public static IReadOnlyList<string> ExtractTokensAccentuated(string? input)
    {
        var normalized = NormalizeAccentuated(input);
        if (string.IsNullOrEmpty(normalized))
            return Array.Empty<string>();

        return normalized.Split(' ', StringSplitOptions.RemoveEmptyEntries);
    }

    public static bool HasMinimumCharacters(string? input, int minCharacters = 2)
    {
        if (minCharacters <= 1)
        {
            return !string.IsNullOrWhiteSpace(input);
        }

        var normalized = Normalize(input);
        if (string.IsNullOrWhiteSpace(normalized))
            return false;

        var charactersOnly = normalized.Replace(" ", string.Empty);
        return charactersOnly.Length >= minCharacters;
    }

    /// <summary>
    /// Builds a Vietnamese accent-insensitive substring search, including single characters.
    /// Npgsql translates Regex.IsMatch to SQL so filtering happens before pagination.
    /// </summary>
    public static Expression<Func<T, bool>> BuildVietnameseTextSearchPredicate<T>(
        string? input,
        params Expression<Func<T, string?>>[] fields)
    {
        if (string.IsNullOrWhiteSpace(input))
            return _ => true;

        if (fields.Length == 0)
            return _ => false;

        var pattern = BuildVietnameseSearchPattern(input);
        Expression<Func<T, bool>>? predicate = null;
        foreach (var field in fields)
        {
            var notNull = Expression.NotEqual(field.Body, Expression.Constant(null, typeof(string)));
            var isMatch = Expression.Call(
                typeof(Regex), nameof(Regex.IsMatch), Type.EmptyTypes,
                field.Body, Expression.Constant(pattern), Expression.Constant(RegexOptions.IgnoreCase));
            var fieldPredicate = Expression.Lambda<Func<T, bool>>(
                Expression.AndAlso(notNull, isMatch), field.Parameters);
            predicate = predicate is null ? fieldPredicate : ExpressionExtensions.OrElse(predicate, fieldPredicate);
        }

        return predicate ?? (_ => false);
    }

    private static string BuildVietnameseSearchPattern(string input)
    {
        var normalized = Normalize(input);
        // Punctuation-only input is literal text, never user-provided regex syntax.
        if (normalized.Length == 0)
            return Regex.Escape(input.Trim());

        var pattern = new StringBuilder();
        foreach (var character in normalized)
        {
            if (character == ' ')
            {
                pattern.Append(VietnameseSeparatorPattern);
                continue;
            }

            var equivalents = character switch
            {
                'a' => "aàáảãạăằắẳẵặâầấẩẫậ",
                'd' => "dđ",
                'e' => "eèéẻẽẹêềếểễệ",
                'i' => "iìíỉĩị",
                'o' => "oòóỏõọôồốổỗộơờớởỡợ",
                'u' => "uùúủũụưừứửữự",
                'y' => "yỳýỷỹỵ",
                _ => null
            };
            // Include uppercase variants explicitly for PostgreSQL C locales.
            pattern.Append(equivalents is null
                ? Regex.Escape(character.ToString())
                : "[" + equivalents + equivalents.ToUpperInvariant() + "]");
            // Support text stored with decomposed Unicode accents as well.
            pattern.Append("[\u0300-\u036f]*");
        }

        return pattern.ToString();
    }

    public static Expression<Func<T, bool>> BuildTextSearchPredicate<T>(
        string? input,
        params Expression<Func<T, string?>>[] fields)
    {
        if (string.IsNullOrWhiteSpace(input))
        {
            return _ => true;
        }

        if (!HasMinimumCharacters(input))
        {
            return _ => false;
        }

        var normalizedSearch = Normalize(input);
        if (string.IsNullOrWhiteSpace(normalizedSearch) || fields.Length == 0)
        {
            return _ => false;
        }

        Expression<Func<T, bool>>? predicate = null;
        foreach (var field in fields)
        {
            var fieldPredicate = BuildContainsPredicate(field, normalizedSearch);
            predicate = predicate is null
                ? fieldPredicate
                : ExpressionExtensions.OrElse(predicate, fieldPredicate);
        }

        return predicate ?? (_ => false);
    }

    private static Expression<Func<T, bool>> BuildContainsPredicate<T>(
        Expression<Func<T, string?>> field,
        string normalizedSearch)
    {
        var body = field.Body;
        var notNull = Expression.NotEqual(
            body,
            Expression.Constant(null, typeof(string)));

        var toLower = Expression.Call(
            body,
            typeof(string).GetMethod(nameof(string.ToLower), Type.EmptyTypes)!);

        var contains = Expression.Call(
            toLower,
            typeof(string).GetMethod(nameof(string.Contains), [typeof(string)])!,
            Expression.Constant(normalizedSearch));

        return Expression.Lambda<Func<T, bool>>(
            Expression.AndAlso(notNull, contains),
            field.Parameters);
    }

    public static bool IsShortToken(string token)
        => token.Length <= 3;

    public static string ToContainsLikePattern(string token)
        => $"%{EscapeLikePattern(token)}%";

    public static WordBoundaryLikePattern ToWordBoundaryLikePattern(string token)
    {
        var escapedToken = EscapeLikePattern(token);
        return new WordBoundaryLikePattern(
            Token: token,
            PrefixPattern: $"{escapedToken} %",
            InfixPattern: $"% {escapedToken} %",
            SuffixPattern: $"% {escapedToken}");
    }

    public static string EscapeLikePattern(string input)
    {
        return input
            .Replace(@"\", @"\\")
            .Replace("%", @"\%")
            .Replace("_", @"\_");
    }

    public static string BuildStoreSearch(string name)
    {
        return Normalize(name);
    }
}
