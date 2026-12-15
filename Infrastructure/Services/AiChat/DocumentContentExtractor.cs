using System.IO.Compression;
using System.Text;
using System.Text.RegularExpressions;
using System.Xml.Linq;
using Application.Interfaces.Services.AiChat;
using ClosedXML.Excel;

namespace Infrastructure.Services.AiChat;

internal static partial class DocumentContentExtractor
{
    public const int MaxTextChars = 60_000;
    public const long MaxOfficeReadBytes = 100 * 1024 * 1024;
    public const long MaxPdfAttachBytes = 10 * 1024 * 1024;
    public const long MaxImageAttachBytes = 5 * 1024 * 1024;

    public sealed record ExtractedDocumentResult(
        string Mode,
        string? ExtractedText = null,
        bool Truncated = false,
        AiToolFileAttachment? FileAttachment = null,
        string? Note = null);

    public static async Task<ExtractedDocumentResult> ExtractAsync(
        Stream stream,
        string fileName,
        string contentType,
        long reportedSizeBytes,
        CancellationToken cancellationToken)
    {
        var ext = Path.GetExtension(fileName ?? string.Empty).ToLowerInvariant();
        var mime = (contentType ?? string.Empty).Split(';')[0].Trim().ToLowerInvariant();

        if (ext == ".pdf" || mime == "application/pdf")
            return await ReadAsOpenAiFileAsync(stream, fileName ?? "document.pdf", "application/pdf", isImage: false, MaxPdfAttachBytes, reportedSizeBytes, cancellationToken);

        if (ext is ".png" or ".jpg" or ".jpeg" or ".webp" || mime is "image/png" or "image/jpeg" or "image/webp")
        {
            var resolvedMime = mime is "image/png" or "image/jpeg" or "image/webp"
                ? mime
                : ext switch
                {
                    ".png" => "image/png",
                    ".webp" => "image/webp",
                    _ => "image/jpeg"
                };
            return await ReadAsOpenAiFileAsync(stream, fileName ?? "image", resolvedMime, isImage: true, MaxImageAttachBytes, reportedSizeBytes, cancellationToken);
        }

        if (ext is ".txt" or ".md" or ".csv" or ".json" or ".xml" or ".html" or ".htm" or ".log" ||
            mime.StartsWith("text/", StringComparison.Ordinal) ||
            mime is "application/json" or "application/xml")
        {
            var bytes = await ReadBoundedBytesAsync(stream, 2 * 1024 * 1024, cancellationToken);
            if (bytes is null)
                return new ExtractedDocumentResult("unsupported", Note: "Text file exceeds the 2 MiB inline read limit.");

            var text = Encoding.UTF8.GetString(bytes);
            var (clipped, truncated) = ClipText(text);
            return new ExtractedDocumentResult("text", ExtractedText: clipped, Truncated: truncated);
        }

        if (ext == ".docx" || mime == "application/vnd.openxmlformats-officedocument.wordprocessingml.document")
            return await ExtractOfficeAsync(stream, reportedSizeBytes, ExtractDocxText, cancellationToken);

        if (ext == ".pptx" || mime == "application/vnd.openxmlformats-officedocument.presentationml.presentation")
            return await ExtractOfficeAsync(stream, reportedSizeBytes, ExtractPptxText, cancellationToken);

        if (ext == ".xlsx" || mime == "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet")
            return await ExtractOfficeAsync(stream, reportedSizeBytes, ExtractXlsxText, cancellationToken);

        return new ExtractedDocumentResult(
            "unsupported",
            Note: $"File type '{(string.IsNullOrWhiteSpace(ext) ? mime : ext)}' is not supported for direct text extraction or OpenAI file attachment.");
    }

    private static async Task<ExtractedDocumentResult> ReadAsOpenAiFileAsync(
        Stream stream,
        string fileName,
        string mimeType,
        bool isImage,
        long maxBytes,
        long reportedSizeBytes,
        CancellationToken cancellationToken)
    {
        if (reportedSizeBytes > maxBytes)
        {
            return new ExtractedDocumentResult(
                "too_large",
                Note: $"File size ({reportedSizeBytes} bytes) exceeds the {maxBytes / (1024 * 1024)} MiB limit for OpenAI {(isImage ? "image_url" : "file")} attachment.");
        }

        var bytes = await ReadBoundedBytesAsync(stream, maxBytes, cancellationToken);
        if (bytes is null)
        {
            return new ExtractedDocumentResult(
                "too_large",
                Note: $"File stream exceeds the {maxBytes / (1024 * 1024)} MiB limit for OpenAI {(isImage ? "image_url" : "file")} attachment.");
        }

        var dataUrl = $"data:{mimeType};base64,{Convert.ToBase64String(bytes)}";
        var attachment = new AiToolFileAttachment(fileName, mimeType, dataUrl, isImage);
        return new ExtractedDocumentResult(
            isImage ? "openai_image" : "openai_file",
            FileAttachment: attachment,
            Note: isImage
                ? "Image attached in the follow-up user message using OpenAI image_url format."
                : "PDF file attached in the follow-up user message using OpenAI file format.");
    }

    private static async Task<ExtractedDocumentResult> ExtractOfficeAsync(
        Stream stream,
        long reportedSizeBytes,
        Func<Stream, string> extractor,
        CancellationToken cancellationToken)
    {
        if (reportedSizeBytes > MaxOfficeReadBytes)
        {
            return new ExtractedDocumentResult(
                "too_large",
                Note: $"Office document ({reportedSizeBytes} bytes) exceeds the {MaxOfficeReadBytes / (1024 * 1024)} MiB extraction limit.");
        }

        var tempPath = Path.Combine(Path.GetTempPath(), $"bod-ai-office-{Guid.NewGuid():N}.tmp");
        try
        {
            await using var tempStream = new FileStream(
                tempPath,
                FileMode.CreateNew,
                FileAccess.ReadWrite,
                FileShare.None,
                bufferSize: 81920,
                FileOptions.Asynchronous | FileOptions.DeleteOnClose);

            var withinLimit = await CopyBoundedAsync(stream, tempStream, MaxOfficeReadBytes, cancellationToken);
            if (!withinLimit)
            {
                return new ExtractedDocumentResult(
                    "too_large",
                    Note: $"Office document exceeds the {MaxOfficeReadBytes / (1024 * 1024)} MiB extraction limit.");
            }

            tempStream.Position = 0;
            var rawText = extractor(tempStream);
            var (clipped, truncated) = ClipText(rawText);
            return new ExtractedDocumentResult("text", ExtractedText: clipped, Truncated: truncated);
        }
        catch (Exception ex)
        {
            return new ExtractedDocumentResult("error", Note: $"Unable to parse Office document content: {ex.Message}");
        }
    }

    private static string ExtractDocxText(Stream stream)
    {
        using var archive = new ZipArchive(stream, ZipArchiveMode.Read, leaveOpen: true);
        var entry = archive.GetEntry("word/document.xml");
        if (entry is null)
            return string.Empty;

        using var entryStream = entry.Open();
        var doc = XDocument.Load(entryStream);
        XNamespace w = "http://schemas.openxmlformats.org/wordprocessingml/2006/main";

        var sb = new StringBuilder();
        foreach (var paragraph in doc.Descendants(w + "p"))
        {
            var line = string.Concat(paragraph.Descendants(w + "t").Select(t => t.Value));
            if (!string.IsNullOrWhiteSpace(line))
                sb.AppendLine(line);

            if (sb.Length >= MaxTextChars + 256)
                break;
        }

        return sb.ToString();
    }

    private static string ExtractPptxText(Stream stream)
    {
        using var archive = new ZipArchive(stream, ZipArchiveMode.Read, leaveOpen: true);
        var slideEntries = archive.Entries
            .Where(e => SlidePathRegex().IsMatch(e.FullName))
            .OrderBy(e =>
            {
                var match = SlidePathRegex().Match(e.FullName);
                return match.Success && int.TryParse(match.Groups[1].Value, out var n) ? n : int.MaxValue;
            })
            .ToList();

        XNamespace a = "http://schemas.openxmlformats.org/drawingml/2006/main";
        var sb = new StringBuilder();

        for (var i = 0; i < slideEntries.Count; i++)
        {
            using var entryStream = slideEntries[i].Open();
            var doc = XDocument.Load(entryStream);
            var texts = doc.Descendants(a + "t")
                .Select(t => t.Value)
                .Where(v => !string.IsNullOrWhiteSpace(v))
                .ToList();

            if (texts.Count == 0)
                continue;

            sb.AppendLine($"--- Slide {i + 1} ---");
            sb.AppendLine(string.Join(" ", texts));
            sb.AppendLine();

            if (sb.Length >= MaxTextChars + 256)
                break;
        }

        return sb.ToString();
    }

    private static string ExtractXlsxText(Stream stream)
    {
        using var workbook = new XLWorkbook(stream);
        var sb = new StringBuilder();

        foreach (var worksheet in workbook.Worksheets)
        {
            var range = worksheet.RangeUsed();
            if (range is null)
                continue;

            sb.AppendLine($"=== Sheet: {worksheet.Name} ===");
            foreach (var row in range.RowsUsed())
            {
                var cells = row.CellsUsed()
                    .Select(c => c.GetFormattedString().Replace('\r', ' ').Replace('\n', ' ').Trim())
                    .ToList();

                if (cells.Count > 0)
                    sb.AppendLine(string.Join(" | ", cells));

                if (sb.Length >= MaxTextChars + 256)
                    return sb.ToString();
            }

            sb.AppendLine();
        }

        return sb.ToString();
    }

    private static async Task<bool> CopyBoundedAsync(
        Stream source,
        Stream destination,
        long maxBytes,
        CancellationToken cancellationToken)
    {
        var buffer = new byte[81920];
        long total = 0;

        while (true)
        {
            var read = await source.ReadAsync(buffer, cancellationToken);
            if (read == 0)
                return true;

            total += read;
            if (total > maxBytes)
                return false;

            await destination.WriteAsync(buffer.AsMemory(0, read), cancellationToken);
        }
    }

    private static async Task<byte[]?> ReadBoundedBytesAsync(
        Stream stream,
        long maxBytes,
        CancellationToken cancellationToken)
    {
        using var ms = new MemoryStream();
        var buffer = new byte[81920];
        long total = 0;

        while (true)
        {
            var read = await stream.ReadAsync(buffer, cancellationToken);
            if (read == 0)
                break;

            total += read;
            if (total > maxBytes)
                return null;

            ms.Write(buffer, 0, read);
        }

        return ms.ToArray();
    }

    private static (string Text, bool Truncated) ClipText(string text)
    {
        if (text.Length <= MaxTextChars)
            return (text, false);

        return (text[..MaxTextChars] + "\n...[truncated]", true);
    }

    [GeneratedRegex(@"^ppt/slides/slide(\d+)\.xml$", RegexOptions.IgnoreCase)]
    private static partial Regex SlidePathRegex();
}
