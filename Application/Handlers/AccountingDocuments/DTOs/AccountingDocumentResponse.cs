using Domain.Entities.Business;
using Domain.Enums;
using Microsoft.AspNetCore.Http;

namespace Application.Handlers.AccountingDocuments.DTOs;

public class AccountingDocumentResponse
{
    public ulong Id { get; set; }
    public ulong CategoryId { get; set; }
    public string CategoryCode { get; set; } = string.Empty;
    public string CategoryName { get; set; } = string.Empty;
    public int Year { get; set; }
    public string Title { get; set; } = string.Empty;
    public string? PeriodLabel { get; set; }
    public DateOnly DocumentDate { get; set; }
    public AccountingDocumentStatus Status { get; set; }
    public ulong FileAttachmentId { get; set; }
    public string FileName { get; set; } = string.Empty;
    public long FileSizeBytes { get; set; }
    public string ContentType { get; set; } = "application/pdf";
    public ulong? CreatorId { get; set; }
    public DateTime? CreatedAt { get; set; }
    public ulong? LastModifierId { get; set; }
    public DateTime? LastModifiedAt { get; set; }

    public static AccountingDocumentResponse From(AccountingDocument entity) => new()
    {
        Id = entity.Id,
        CategoryId = entity.CategoryId,
        CategoryCode = entity.Category?.Code ?? string.Empty,
        CategoryName = entity.Category?.Name ?? string.Empty,
        Year = entity.Year,
        Title = entity.Title,
        PeriodLabel = entity.PeriodLabel,
        DocumentDate = entity.DocumentDate,
        Status = entity.Status,
        FileAttachmentId = entity.FileAttachmentId,
        FileName = entity.FileAttachment?.FileName ?? string.Empty,
        FileSizeBytes = entity.FileAttachment?.Size ?? 0,
        ContentType = entity.FileAttachment?.ContentType ?? "application/pdf",
        CreatorId = entity.CreatorId,
        CreatedAt = entity.CreatedAt,
        LastModifierId = entity.LastModifierId,
        LastModifiedAt = entity.LastModifiedAt
    };
}

public class AccountingDocumentCategoryGroupResponse
{
    public ulong CategoryId { get; set; }
    public string CategoryCode { get; set; } = string.Empty;
    public string CategoryName { get; set; } = string.Empty;
    public int SortOrder { get; set; }
    public List<AccountingDocumentResponse> Documents { get; set; } = [];
}

public class AccountingDocumentFileResult
{
    public Stream Stream { get; set; } = Stream.Null;
    public string FileName { get; set; } = string.Empty;
    public string ContentType { get; set; } = "application/pdf";
    public long Size { get; set; }
}

internal static class AccountingDocumentPdfValidation
{
    public const long MaxPdfSizeBytes = 20 * 1024 * 1024; // 20 MB
    private static readonly byte[] PdfHeader = "%PDF-"u8.ToArray();

    public static bool HasPdfExtension(IFormFile? file) =>
        file != null && string.Equals(Path.GetExtension(file.FileName), ".pdf", StringComparison.OrdinalIgnoreCase);

    public static bool HasValidSize(IFormFile? file) =>
        file != null && file.Length > 0 && file.Length <= MaxPdfSizeBytes;

    public static bool HasPdfSignature(IFormFile? file)
    {
        if (file == null || file.Length < PdfHeader.Length) return false;

        try
        {
            using var stream = file.OpenReadStream();
            Span<byte> header = stackalloc byte[PdfHeader.Length];
            var read = stream.Read(header);
            return read == PdfHeader.Length && header.SequenceEqual(PdfHeader);
        }
        catch
        {
            return false;
        }
    }
}
