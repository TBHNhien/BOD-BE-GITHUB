using System.Text;
using Application.Common.Helpers;
using Microsoft.AspNetCore.Http;

namespace Application.Handlers.Aop.DTOs;

internal static class AopFileValidation
{
    public static string? GetContentType(string fileName) => Path.GetExtension(fileName).ToLowerInvariant() switch
    {
        ".pdf" => "application/pdf",
        ".png" => "image/png",
        ".jpg" or ".jpeg" => "image/jpeg",
        ".csv" => "text/csv",
        ".txt" => "text/plain",
        _ => OfficeUploadValidation.GetContentType(fileName)
    };

    public static bool CanPreview(string? contentType) =>
        contentType is "application/pdf" or "image/png" or "image/jpeg";

    public static bool HasSupportedExtension(IFormFile? file) =>
        file != null && GetContentType(file.FileName) != null;

    public static bool HasValidSize(IFormFile? file) =>
        file is { Length: > 0 and <= AopConstants.MaxFileSizeBytes };

    public static bool HasValidContent(IFormFile? file)
    {
        if (file == null)
            return false;

        return GetContentType(file.FileName) switch
        {
            "application/pdf" => OfficeUploadValidation.HasSignature(file, "%PDF-"u8),
            "image/png" or "image/jpeg" => FileSecurityHelper.ValidateFile(file) == null,
            "text/csv" or "text/plain" => IsSafePlainText(file),
            null => false,
            _ => OfficeUploadValidation.HasValidContent(file)
        };
    }

    private static bool IsSafePlainText(IFormFile file)
    {
        try
        {
            using var stream = file.OpenReadStream();
            var sampleSize = (int)Math.Min(file.Length, 8192);
            var buffer = new byte[sampleSize];
            var read = stream.Read(buffer, 0, sampleSize);
            if (read == 0)
                return false;

            // Reject binary files disguised as .txt/.csv (null bytes).
            for (var i = 0; i < read; i++)
            {
                if (buffer[i] == 0)
                    return false;
            }

            // Reject executable HTML/SVG payloads disguised as text.
            var text = Encoding.UTF8.GetString(buffer, 0, read);
            if (text.Contains("<html", StringComparison.OrdinalIgnoreCase)
                || text.Contains("<svg", StringComparison.OrdinalIgnoreCase)
                || text.Contains("<script", StringComparison.OrdinalIgnoreCase))
            {
                return false;
            }

            return true;
        }
        catch
        {
            return false;
        }
    }
}
