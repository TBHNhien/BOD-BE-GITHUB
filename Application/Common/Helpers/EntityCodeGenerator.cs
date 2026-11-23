using System.Globalization;
using System.Text.RegularExpressions;

namespace Application.Common.Helpers;

internal static class EntityCodeGenerator
{
    private const int MaxLength = 10;
    private const int MaxSequence = 99_999_999;

    public static async Task<string?> GenerateAsync(
        string name,
        string fallback,
        Func<string, CancellationToken, Task<bool>> codeExistsAsync,
        CancellationToken cancellationToken)
    {
        var prefix = Regex.Replace(SearchNormalizer.NormalizeName(name), "[^a-z0-9]+", "-")
            .Trim('-')
            .ToUpperInvariant();
        if (prefix.Length == 0)
            prefix = fallback;

        for (var sequence = 1; sequence <= MaxSequence; sequence++)
        {
            cancellationToken.ThrowIfCancellationRequested();
            var suffix = sequence == 1 ? string.Empty : "-" + sequence.ToString(CultureInfo.InvariantCulture);
            var length = Math.Min(prefix.Length, MaxLength - suffix.Length);
            var code = prefix[..length].TrimEnd('-') + suffix;

            if (!await codeExistsAsync(code, cancellationToken))
                return code;
        }

        return null;
    }
}
