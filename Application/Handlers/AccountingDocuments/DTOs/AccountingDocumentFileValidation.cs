using Application.Common.Helpers;
using Microsoft.AspNetCore.Http;

namespace Application.Handlers.AccountingDocuments.DTOs;

internal static class AccountingDocumentFileValidation
{
    public static string? GetContentType(string fileName) => Path.GetExtension(fileName).ToLowerInvariant() switch
    {
        ".pdf" => "application/pdf",
        ".png" => "image/png",
        ".jpg" or ".jpeg" => "image/jpeg",
        _ => OfficeUploadValidation.GetContentType(fileName)
    };

    public static bool HasSupportedExtension(IFormFile? file) =>
        file != null && GetContentType(file.FileName) != null;

    public static bool HasValidSize(IFormFile? file) =>
        file is { Length: > 0 and <= 20 * 1024 * 1024 };

    public static bool HasValidContent(IFormFile? file)
    {
        if (file == null) return false;

        return GetContentType(file.FileName) switch
        {
            "application/pdf" => OfficeUploadValidation.HasSignature(file, "%PDF-"u8),
            "image/png" or "image/jpeg" => FileSecurityHelper.ValidateFile(file) == null,
            null => false,
            _ => OfficeUploadValidation.HasValidContent(file)
        };
    }
}
