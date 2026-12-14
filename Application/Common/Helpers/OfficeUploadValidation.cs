using System.IO.Compression;
using Microsoft.AspNetCore.Http;

namespace Application.Common.Helpers;

internal static class OfficeUploadValidation
{
    private static ReadOnlySpan<byte> CompoundFileSignature => [0xD0, 0xCF, 0x11, 0xE0, 0xA1, 0xB1, 0x1A, 0xE1];

    public static string? GetContentType(string fileName, bool includePresentations = false) =>
        Path.GetExtension(fileName).ToLowerInvariant() switch
        {
            ".doc" => "application/msword",
            ".docx" => "application/vnd.openxmlformats-officedocument.wordprocessingml.document",
            ".xls" => "application/vnd.ms-excel",
            ".xlsx" => "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet",
            ".ppt" when includePresentations => "application/vnd.ms-powerpoint",
            ".pptx" when includePresentations => "application/vnd.openxmlformats-officedocument.presentationml.presentation",
            _ => null
        };

    public static bool HasValidContent(IFormFile file, bool includePresentations = false) =>
        Path.GetExtension(file.FileName).ToLowerInvariant() switch
        {
            ".doc" or ".xls" => file.Length >= 512 && HasSignature(file, CompoundFileSignature),
            ".ppt" when includePresentations => file.Length >= 512 && HasSignature(file, CompoundFileSignature),
            ".docx" => IsOfficePackage(file, "word/document.xml"),
            ".xlsx" => IsOfficePackage(file, "xl/workbook.xml"),
            ".pptx" when includePresentations => IsOfficePackage(file, "ppt/presentation.xml"),
            _ => false
        };

    public static bool HasSignature(IFormFile file, ReadOnlySpan<byte> signature)
    {
        if (file.Length < signature.Length) return false;
        try
        {
            using var stream = file.OpenReadStream();
            Span<byte> header = stackalloc byte[signature.Length];
            stream.ReadExactly(header);
            return header.SequenceEqual(signature);
        }
        catch (IOException)
        {
            return false;
        }
    }

    private static bool IsOfficePackage(IFormFile file, string mainPart)
    {
        if (file.Length < 22) return false;
        try
        {
            using var stream = file.OpenReadStream();
            using var zip = new ZipArchive(stream, ZipArchiveMode.Read);
            const long maxUncompressedSize = 100 * 1024 * 1024;
            return zip.Entries.Count <= 2000
                && zip.Entries.All(entry => entry.Length <= maxUncompressedSize)
                && zip.Entries.Sum(entry => entry.Length) <= maxUncompressedSize
                && zip.GetEntry("[Content_Types].xml") != null
                && zip.GetEntry(mainPart) != null
                && !zip.Entries.Any(entry => entry.FullName.EndsWith("vbaProject.bin", StringComparison.OrdinalIgnoreCase));
        }
        catch (Exception exception) when (exception is InvalidDataException or ArgumentException or IOException)
        {
            return false;
        }
    }
}
