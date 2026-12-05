using Application.Common.Constants;
using Microsoft.AspNetCore.Http;
using System.IO;
using System.Linq;
using System.Collections.Generic;

namespace Application.Common.Helpers;

public static class FileSecurityHelper
{
    private static readonly string[] ImageExt = { ".jpg", ".jpeg", ".png", ".gif", ".webp", ".svg", ".csv", ".pdf" };

    private static readonly string[] WhiteListMimeType =
        new[] { "image/gif", "image/jpeg", "image/png", "image/webp", "image/svg+xml", "text/csv", "application/pdf" };

    private static readonly Dictionary<string, string> MimeMapping = new()
    {
        { ".jpg", "image/jpeg" },
        { ".jpeg", "image/jpeg" },
        { ".png", "image/png" },
        { ".gif", "image/gif" },
        { ".webp", "image/webp" },
        { ".svg", "image/svg+xml" },
        { ".csv", "text/csv" },
        { ".pdf", "application/pdf" }
    };

    private static readonly byte[] BMP = { 66, 77 };
    private static readonly byte[] DOC = { 208, 207, 17, 224, 161, 177, 26, 225 };
    private static readonly byte[] EXE_DLL = { 77, 90 };
    private static readonly byte[] GIF = { 71, 73, 70, 56 };
    private static readonly byte[] ICO = { 0, 0, 1, 0 };
    private static readonly byte[] JPG = { 255, 216, 255 };
    private static readonly byte[] MP3 = { 255, 251, 48 };
    private static readonly byte[] OGG = { 79, 103, 103, 83, 0, 2, 0, 0, 0, 0, 0, 0, 0, 0 };
    private static readonly byte[] PDF = { 37, 80, 68, 70, 45, 49, 46 };
    private static readonly byte[] PNG = { 137, 80, 78, 71, 13, 10, 26, 10, 0, 0, 0, 13, 73, 72, 68, 82 };
    private static readonly byte[] RAR = { 82, 97, 114, 33, 26, 7, 0 };
    private static readonly byte[] SWF = { 70, 87, 83 };
    private static readonly byte[] TIFF = { 73, 73, 42, 0 };
    private static readonly byte[] TORRENT = { 100, 56, 58, 97, 110, 110, 111, 117, 110, 99, 101 };
    private static readonly byte[] TTF = { 0, 1, 0, 0, 0 };
    private static readonly byte[] WAV_AVI = { 82, 73, 70, 70 };
    private static readonly byte[] WMV_WMA = { 48, 38, 178, 117, 142, 102, 207, 17, 166, 217, 0, 170, 0, 98, 206, 108 };
    private static readonly byte[] ZIP_DOCX = { 80, 75, 3, 4 };
    private static readonly byte[] RIFF = { 82, 73, 70, 70 };
    private static readonly byte[] WEBP = { 87, 69, 66, 80 };

    public static string? ValidateFile(IFormFile file)
    {
        var fileExt = Path.GetExtension(file.FileName).ToLowerInvariant();
        if (!ImageExt.Contains(fileExt))
        {
            return MessageConstants.FileAttachment.InvalidExtension(file.FileName, string.Join(", ", ImageExt));
        }

        using var stream = file.OpenReadStream();
        byte[] buffer = new byte[256];
        int bytesRead = stream.Read(buffer, 0, 256);
        byte[] arr = buffer.Take(bytesRead).ToArray();

        var mimeType = GetMimeType(arr, file.FileName);

        if (!WhiteListMimeType.Contains(mimeType))
        {
            return MessageConstants.FileAttachment.InvalidMimeType(file.FileName);
        }

        if (mimeType == "image/svg+xml" && !IsValidSvg(file))
        {
            return MessageConstants.FileAttachment.UnsafeSvg(file.FileName);
        }

        if (MimeMapping.TryGetValue(fileExt, out var mappedMime) && mappedMime == mimeType)
        {
            return null; // Valid
        }

        return MessageConstants.FileAttachment.MimeTypeMismatch(file.FileName);
    }

    private static string GetMimeType(byte[] file, string fileName)
    {
        string mime = "application/octet-stream";

        if (string.IsNullOrWhiteSpace(fileName)) return mime;

        var extension = Path.GetExtension(fileName).ToUpperInvariant();

        if (file.Length >= 12 && file.Take(4).SequenceEqual(RIFF) && file.Skip(8).Take(4).SequenceEqual(WEBP)) mime = "image/webp";
        else if (file.Length >= 2 && file.Take(2).SequenceEqual(BMP)) mime = "image/bmp";
        else if (file.Length >= 8 && file.Take(8).SequenceEqual(DOC)) mime = "application/msword";
        else if (file.Length >= 2 && file.Take(2).SequenceEqual(EXE_DLL)) mime = "application/x-msdownload";
        else if (file.Length >= 4 && file.Take(4).SequenceEqual(GIF)) mime = "image/gif";
        else if (file.Length >= 4 && file.Take(4).SequenceEqual(ICO)) mime = "image/x-icon";
        else if (file.Length >= 3 && file.Take(3).SequenceEqual(JPG)) mime = "image/jpeg";
        else if (file.Length >= 3 && file.Take(3).SequenceEqual(MP3)) mime = "audio/mpeg";
        else if (file.Length >= 14 && file.Take(14).SequenceEqual(OGG))
        {
            if (extension == ".OGX") mime = "application/ogg";
            else if (extension == ".OGA") mime = "audio/ogg";
            else mime = "video/ogg";
        }
        else if (file.Length >= 7 && file.Take(7).SequenceEqual(PDF)) mime = "application/pdf";
        else if (file.Length >= 16 && file.Take(16).SequenceEqual(PNG)) mime = "image/png";
        else if (file.Length >= 7 && file.Take(7).SequenceEqual(RAR)) mime = "application/x-rar-compressed";
        else if (file.Length >= 3 && file.Take(3).SequenceEqual(SWF)) mime = "application/x-shockwave-flash";
        else if (file.Length >= 4 && file.Take(4).SequenceEqual(TIFF)) mime = "image/tiff";
        else if (file.Length >= 11 && file.Take(11).SequenceEqual(TORRENT)) mime = "application/x-bittorrent";
        else if (file.Length >= 5 && file.Take(5).SequenceEqual(TTF)) mime = "application/x-font-ttf";
        else if (file.Length >= 4 && file.Take(4).SequenceEqual(WAV_AVI)) mime = extension == ".AVI" ? "video/x-msvideo" : "audio/x-wav";
        else if (file.Length >= 16 && file.Take(16).SequenceEqual(WMV_WMA)) mime = extension == ".WMA" ? "audio/x-ms-wma" : "video/x-ms-wmv";
        else if (file.Length >= 4 && file.Take(4).SequenceEqual(ZIP_DOCX))
        {
            mime = extension == ".DOCX"
                ? "application/vnd.openxmlformats-officedocument.wordprocessingml.document"
                : "application/x-zip-compressed";
        }
        else
        {
            mime = extension == ".SVG" ? "image/svg+xml" : "text/csv";
        }

        return mime;
    }

    private static bool IsValidSvg(IFormFile file)
    {
        try
        {
            using var stream = file.OpenReadStream();
            using var reader = new StreamReader(stream);
            var content = reader.ReadToEnd();

            return content.Contains("<svg") && content.Contains("</svg>") && !content.Contains("<script") &&
                   !content.Contains("</script>") && !content.Contains("<html") &&
                   !content.Contains("</html>") && !content.Contains("<form") &&
                   !content.Contains("</form>") && !content.Contains("!DOCTYPE html");
        }
        catch
        {
            return false;
        }
    }
}
