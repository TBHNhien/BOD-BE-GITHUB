using Application.Common.Helpers;
using Microsoft.AspNetCore.Http;

namespace Application.Handlers.Documents.Helpers;

public static class DocumentFileValidation
{
    public const long MaxFileSizeBytes = 20L * 1024 * 1024; // 20 MB (aligned with Project & Accounting documents)

    public static string? GetContentType(string? fileName)
    {
        if (string.IsNullOrWhiteSpace(fileName)) return null;
        return Path.GetExtension(fileName.Trim()).ToLowerInvariant() switch
        {
            ".pdf" => "application/pdf",
            ".png" => "image/png",
            ".jpg" or ".jpeg" => "image/jpeg",
            ".webp" => "image/webp",
            ".txt" => "text/plain",
            ".md" => "text/markdown",
            _ => OfficeUploadValidation.GetContentType(fileName.Trim(), includePresentations: true)
        };
    }

    public static bool HasSupportedExtension(string? fileName) => GetContentType(fileName) != null;

    public static bool HasSupportedExtension(IFormFile? file) => file != null && HasSupportedExtension(file.FileName);

    public static bool HasValidSize(IFormFile? file) =>
        file is { Length: > 0 and <= MaxFileSizeBytes };

    public static string GetFileType(string? fileName)
    {
        if (string.IsNullOrWhiteSpace(fileName)) return "FILE";
        var ext = Path.GetExtension(fileName.Trim()).TrimStart('.').ToUpperInvariant();
        return ext switch
        {
            "" => "FILE",
            "JPEG" => "JPG",
            _ => ext
        };
    }

    public static bool HasValidContent(IFormFile? file)
    {
        if (file == null || file.Length <= 0) return false;

        return GetContentType(file.FileName) switch
        {
            "application/pdf" => OfficeUploadValidation.HasSignature(file, "%PDF-"u8),
            "image/png" or "image/jpeg" or "image/webp" => FileSecurityHelper.ValidateFile(file) == null,
            "text/plain" or "text/markdown" => IsSafePlainText(file),
            null => false,
            _ => OfficeUploadValidation.HasValidContent(file, includePresentations: true)
        };
    }

    private static bool IsSafePlainText(IFormFile file)
    {
        try
        {
            using var stream = file.OpenReadStream();
            var sampleLength = (int)Math.Min(file.Length, 8192);
            var buffer = new byte[sampleLength];
            var bytesRead = stream.Read(buffer, 0, sampleLength);
            for (var i = 0; i < bytesRead; i++)
            {
                if (buffer[i] == 0)
                    return false;
            }
            return true;
        }
        catch (IOException)
        {
            return false;
        }
    }
}
