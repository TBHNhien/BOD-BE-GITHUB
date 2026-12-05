using System.Security.Cryptography;
using System.Text;
using Application.Interfaces.Services;
using Domain.Enums;
using Slugify;

namespace Infrastructure.Services;

public class HelperService : IHelperService
{
    private readonly Random _random = new();
    private readonly SlugHelper _slugHelper = new();

    public string GetRandomString(int length = 16, LetterCaseEnum letterCase = LetterCaseEnum.NormalCase)
    {
        var characters = new[]
        {
            "0", "1", "2", "3", "4", "5", "6", "7", "8", "9",

            "A", "B", "C", "D", "E", "F", "G", "H", "I", "J",
            "K", "L", "M", "N", "O", "P", "Q", "R", "S", "T",
            "U", "V", "W", "X", "Y", "Z",

            "a", "b", "c", "d", "e", "f", "g", "h", "i", "j",
            "k", "l", "m", "n", "o", "p", "q", "r", "s", "t",
            "u", "v", "w", "x", "y", "z"
        };

        var randomString = string.Empty;
        for (var i = 0; i < length; i++)
            randomString = $"{randomString}{characters[_random.Next(0, characters.Length)]}";

        randomString = letterCase switch
        {
            LetterCaseEnum.UpperCase => randomString.ToUpper(),
            LetterCaseEnum.LowerCase => randomString.ToLower(),
            _ => randomString
        };

        return randomString;
    }

    public string GetRandomStringNumber(int length = 8)
    {
        var characters = new[]
        {
            "0", "1", "2", "3", "4", "5", "6", "7", "8", "9"
        };

        var randomStringNumber = string.Empty;
        for (var i = 0; i < length; i++)
            randomStringNumber = $"{randomStringNumber}{characters[_random.Next(0, characters.Length)]}";

        return randomStringNumber;
    }

    public string GetPublicPhrase(string secretKey, string secretPhrase)
    {
        var hashData = Convert.ToHexString(
            SHA256.HashData(
                Encoding.UTF8.GetBytes($"{secretKey}{secretPhrase}")
            )
        );

        return $"{hashData}{secretPhrase}";
    }

    public byte[] ConvertBase64ToBinaries(string base64String)
    {
        const string base64Sign = ";base64,";

        // data:image/jpeg;base64,/9j/4RhyRXhpZgAASUkq....................
        // var base64Extension = base64String[
        //     ..base64String.IndexOf(base64Sign, StringComparison.OrdinalIgnoreCase)
        // ][5..];

        var base64Data = base64String[
            (base64String.IndexOf(base64Sign, StringComparison.OrdinalIgnoreCase) + 8)..
        ];

        return Convert.FromBase64String(base64Data);
    }

    public string GenerateSlug(string title)
    {
        return _slugHelper.GenerateSlug(title);
    }

    public string GenerateOtp(int digits = 4)
    {
        if (digits is < 1 or > 9)
            throw new ArgumentOutOfRangeException(nameof(digits), "OTP digits must be between 1 and 9.");

        var max = (int)Math.Pow(10, digits);
        var value = RandomNumberGenerator.GetInt32(max);

        return value.ToString().PadLeft(digits, '0');
    }

    public string? DecodePublicPhrase(string secretKey, string publicPhrase)
    {
        if (publicPhrase.Length <= 64) return null;

        var secretPhrase = publicPhrase[64..];

        var expected = GetPublicPhrase(secretKey, secretPhrase);
        if (!expected.Equals(publicPhrase, StringComparison.Ordinal)) return null;

        return secretPhrase;
    }
}