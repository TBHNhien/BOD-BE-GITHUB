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
    public const int MaxIndexTextChars = 400_000;
    public const int MaxIndexUploadBytes = 10 * 1024 * 1024;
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

        // Past the attachment limit the model gets the text of the PDF instead of the file.
        if ((ext == ".pdf" || mime == "application/pdf") && reportedSizeBytes > MaxPdfAttachBytes)
            return await ExtractToTextAsync(stream, reportedSizeBytes, ExtractLargePdfText, "PDF", cancellationToken);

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
            return await ExtractToTextAsync(stream, reportedSizeBytes, ExtractDocxText, "Office", cancellationToken);

        if (ext == ".pptx" || mime == "application/vnd.openxmlformats-officedocument.presentationml.presentation")
            return await ExtractToTextAsync(stream, reportedSizeBytes, ExtractPptxText, "Office", cancellationToken);

        if (ext == ".xlsx" || mime == "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet")
            return await ExtractToTextAsync(stream, reportedSizeBytes, ExtractXlsxText, "Office", cancellationToken);

        return new ExtractedDocumentResult(
            "unsupported",
            Note: $"File type '{(string.IsNullOrWhiteSpace(ext) ? mime : ext)}' is not supported for direct text extraction or OpenAI file attachment.");
    }

    /// <summary>The file itself, unread, for a script that fills it in: a template of any Office kind or a PDF.</summary>
    public static Task<ExtractedDocumentResult> AttachOriginalAsync(
        Stream stream,
        string fileName,
        string contentType,
        long reportedSizeBytes,
        CancellationToken cancellationToken)
    {
        var mime = Path.GetExtension(fileName).ToLowerInvariant() switch
        {
            ".docx" => "application/vnd.openxmlformats-officedocument.wordprocessingml.document",
            ".pptx" => "application/vnd.openxmlformats-officedocument.presentationml.presentation",
            ".xlsx" => "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet",
            ".pdf" => "application/pdf",
            _ => contentType.Split(';')[0].Trim()
        };
        return ReadAsOpenAiFileAsync(stream, fileName, mime, isImage: false, MaxPdfAttachBytes, reportedSizeBytes, cancellationToken);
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

    private static async Task<ExtractedDocumentResult> ExtractToTextAsync(
        Stream stream,
        long reportedSizeBytes,
        Func<Stream, string> extractor,
        string kind,
        CancellationToken cancellationToken)
    {
        if (reportedSizeBytes > MaxOfficeReadBytes)
        {
            return new ExtractedDocumentResult(
                "too_large",
                Note: $"{kind} document ({reportedSizeBytes} bytes) exceeds the {MaxOfficeReadBytes / (1024 * 1024)} MiB extraction limit.");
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
                    Note: $"{kind} document exceeds the {MaxOfficeReadBytes / (1024 * 1024)} MiB extraction limit.");
            }

            tempStream.Position = 0;
            var rawText = extractor(tempStream);
            if (string.IsNullOrWhiteSpace(rawText))
            {
                return new ExtractedDocumentResult(
                    "no_text",
                    Note: $"This {kind} document has no readable text; it probably holds only scanned pages or pictures. Tell the user its content could not be read.");
            }

            var (clipped, truncated) = ClipText(rawText);
            return new ExtractedDocumentResult("text", ExtractedText: clipped, Truncated: truncated);
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            return new ExtractedDocumentResult("error", Note: $"Unable to parse {kind} document content: {ex.Message}");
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

    /// <summary>True for the file formats the AI knowledge index can read.</summary>
    public static bool CanIndex(string? fileName, string? contentType) =>
        IsIndexableText(fileName, contentType) || IndexTextExtractor(fileName, contentType) is not null;

    /// <summary>
    /// What to send to ContextHub: the PDF or Office file itself, which its own extractors read better (scans included),
    /// or the text read here when the file is plain text or past ContextHub's upload limit. Both are null when neither works.
    /// </summary>
    public static async Task<(byte[]? File, string? Text)> ReadForIndexAsync(
        Stream stream,
        string fileName,
        string contentType,
        long reportedSizeBytes,
        CancellationToken cancellationToken)
    {
        if (IsIndexableText(fileName, contentType))
        {
            var bytes = await ReadBoundedBytesAsync(stream, 2 * 1024 * 1024, cancellationToken);
            return (null, bytes is null ? null : ClipIndexText(Encoding.UTF8.GetString(bytes)));
        }

        var extractor = IndexTextExtractor(fileName, contentType);
        if (extractor is null || reportedSizeBytes > MaxOfficeReadBytes)
            return (null, null);

        if (reportedSizeBytes is > 0 and <= MaxIndexUploadBytes)
            return (await ReadBoundedBytesAsync(stream, MaxIndexUploadBytes, cancellationToken), null);

        var tempPath = Path.Combine(Path.GetTempPath(), $"bod-ai-index-{Guid.NewGuid():N}.tmp");
        await using var tempStream = new FileStream(
            tempPath,
            FileMode.CreateNew,
            FileAccess.ReadWrite,
            FileShare.None,
            bufferSize: 81920,
            FileOptions.Asynchronous | FileOptions.DeleteOnClose);

        if (!await CopyBoundedAsync(stream, tempStream, MaxOfficeReadBytes, cancellationToken))
            return (null, null);

        tempStream.Position = 0;
        return (null, ClipIndexText(extractor(tempStream)));
    }

    private static bool IsIndexableText(string? fileName, string? contentType)
    {
        var ext = Path.GetExtension(fileName ?? string.Empty).ToLowerInvariant();
        var mime = MimeOf(contentType);
        return ext is ".txt" or ".md" or ".csv" or ".json" or ".xml" or ".html" or ".htm" ||
               mime.StartsWith("text/", StringComparison.Ordinal) ||
               mime is "application/json" or "application/xml";
    }

    private static Func<Stream, string>? IndexTextExtractor(string? fileName, string? contentType) =>
        (Path.GetExtension(fileName ?? string.Empty).ToLowerInvariant(), MimeOf(contentType)) switch
        {
            (".pdf", _) or (_, "application/pdf") => ExtractPdfText,
            (".docx", _) or (_, "application/vnd.openxmlformats-officedocument.wordprocessingml.document") => ExtractDocxText,
            (".pptx", _) or (_, "application/vnd.openxmlformats-officedocument.presentationml.presentation") => ExtractPptxText,
            (".xlsx", _) or (_, "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet") => ExtractXlsxText,
            _ => null
        };

    private static string MimeOf(string? contentType) =>
        (contentType ?? string.Empty).Split(';')[0].Trim().ToLowerInvariant();

    private static string ExtractPdfText(Stream stream) => ExtractPdfText(stream, MaxIndexTextChars);

    // One character past the limit is enough for ClipText to report that the text was cut.
    private static string ExtractLargePdfText(Stream stream) => ExtractPdfText(stream, MaxTextChars);

    private static string ExtractPdfText(Stream stream, int maxChars)
    {
        using var document = UglyToad.PdfPig.PdfDocument.Open(stream);
        var sb = new StringBuilder();
        foreach (var page in document.GetPages())
        {
            sb.AppendLine(UglyToad.PdfPig.DocumentLayoutAnalysis.TextExtractor.ContentOrderTextExtractor.GetText(page));
            sb.AppendLine();
            if (sb.Length > maxChars)
                break;
        }

        return sb.ToString();
    }

    private static string ClipIndexText(string text) =>
        text.Length <= MaxIndexTextChars ? text : text[..MaxIndexTextChars];

    private static (string Text, bool Truncated) ClipText(string text)
    {
        if (text.Length <= MaxTextChars)
            return (text, false);

        return (text[..MaxTextChars] + "\n...[truncated]", true);
    }

    [GeneratedRegex(@"^ppt/slides/slide(\d+)\.xml$", RegexOptions.IgnoreCase)]
    private static partial Regex SlidePathRegex();
}
