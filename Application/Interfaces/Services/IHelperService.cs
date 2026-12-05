using Domain.Enums;

namespace Application.Interfaces.Services;

public interface IHelperService
{
    public string GetRandomString(int length = 16, LetterCaseEnum letterCase = LetterCaseEnum.NormalCase);

    public string GetRandomStringNumber(int length = 8);

    public string GetPublicPhrase(string secretKey, string secretPhrase);

    public byte[] ConvertBase64ToBinaries(string base64String);

    public string GenerateSlug(string title);

    public string GenerateOtp(int digits = 4);

    string? DecodePublicPhrase(string secretKey, string publicPhrase);
}