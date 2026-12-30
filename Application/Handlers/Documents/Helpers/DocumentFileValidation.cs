using Application.Common.Helpers;
using Microsoft.AspNetCore.Http;

namespace Application.Handlers.Documents.Helpers;

public static class DocumentFileValidation
{
    public const long MaxFileSizeBytes = 20L * 1024 * 1024; // 20 MB for legacy multipart upload through backend
    public const long MaxDirectUploadFileSizeBytes = 1536L * 1024 * 1024; // 1.5 GB for direct upload to Azure Blob Storage

    private static ReadOnlySpan<byte> PdfSignature => "%PDF-"u8;
    private static ReadOnlySpan<byte> PngSignature => [0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A];
    private static ReadOnlySpan<byte> JpegSignature => [0xFF, 0xD8, 0xFF];
    private static ReadOnlySpan<byte> RiffSignature => "RIFF"u8;
    private static ReadOnlySpan<byte> WebpSignature => "WEBP"u8;
    private static ReadOnlySpan<byte> Mp4FtypSignature => "ftyp"u8;
    private static ReadOnlySpan<byte> CompoundFileSignature => [0xD0, 0xCF, 0x11, 0xE0, 0xA1, 0xB1, 0x1A, 0xE1];
    private static ReadOnlySpan<byte> ZipSignature => [0x50, 0x4B, 0x03, 0x04];

    public static string? GetContentType(string? fileName)
    {
        if (string.IsNullOrWhiteSpace(fileName)) return null;
        return Path.GetExtension(fileName.Trim()).ToLowerInvariant() switch
        {
            ".pdf" => "application/pdf",
            ".png" => "image/png",
            ".jpg" or ".jpeg" => "image/jpeg",
            ".webp" => "image/webp",
            ".mp4" => "video/mp4",
            ".txt" => "text/plain",
            ".md" => "text/markdown",
            _ => OfficeUploadValidation.GetContentType(fileName.Trim(), includePresentations: true)
        };
    }

    public static bool HasSupportedExtension(string? fileName) => GetContentType(fileName) != null;

    public static bool HasSupportedExtension(IFormFile? file) => file != null && HasSupportedExtension(file.FileName);

    public static bool HasValidSize(IFormFile? file) =>
        file is { Length: > 0 and <= MaxFileSizeBytes };

    public static bool HasValidDirectUploadSize(long fileSize) =>
        fileSize is > 0 and <= MaxDirectUploadFileSizeBytes;

    public static bool HasValidHeaderBytes(string fileName, ReadOnlySpan<byte> headerBytes)
    {
        if (headerBytes.IsEmpty) return false;

        return GetContentType(fileName) switch
        {
            "application/pdf" => headerBytes.Length >= PdfSignature.Length && headerBytes[..PdfSignature.Length].SequenceEqual(PdfSignature),
            "image/png" => headerBytes.Length >= PngSignature.Length && headerBytes[..PngSignature.Length].SequenceEqual(PngSignature),
            "image/jpeg" => headerBytes.Length >= JpegSignature.Length && headerBytes[..JpegSignature.Length].SequenceEqual(JpegSignature),
            "image/webp" => headerBytes.Length >= 12
                && headerBytes[..4].SequenceEqual(RiffSignature)
                && headerBytes.Slice(8, 4).SequenceEqual(WebpSignature),
            "video/mp4" => headerBytes.Length >= 12
                && headerBytes.Slice(4, 4).SequenceEqual(Mp4FtypSignature),
            "text/plain" or "text/markdown" => headerBytes.IndexOf((byte)0) < 0,
            "application/msword" or "application/vnd.ms-excel" or "application/vnd.ms-powerpoint" =>
                headerBytes.Length >= CompoundFileSignature.Length
                && headerBytes[..CompoundFileSignature.Length].SequenceEqual(CompoundFileSignature),
            "application/vnd.openxmlformats-officedocument.wordprocessingml.document"
                or "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet"
                or "application/vnd.openxmlformats-officedocument.presentationml.presentation" =>
                headerBytes.Length >= ZipSignature.Length
                && headerBytes[..ZipSignature.Length].SequenceEqual(ZipSignature),
            _ => false
        };
    }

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
            "video/mp4" => IsValidMp4(file),
            "text/plain" or "text/markdown" => IsSafePlainText(file),
            null => false,
            _ => OfficeUploadValidation.HasValidContent(file, includePresentations: true)
        };
    }

    private static bool IsValidMp4(IFormFile file)
    {
        if (file.Length < 12) return false;
        try
        {
            using var stream = file.OpenReadStream();
            Span<byte> header = stackalloc byte[12];
            stream.ReadExactly(header);
            return header.Slice(4, 4).SequenceEqual(Mp4FtypSignature);
        }
        catch (IOException)
        {
            return false;
        }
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
