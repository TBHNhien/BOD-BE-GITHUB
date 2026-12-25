using Application.Common.Constants;
using Application.Interfaces.Services;
using Application.Interfaces.Services.Mcp;
using Domain.Enums;
using Infrastructure.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace Infrastructure.Services.Mcp;

public sealed class AccountingMcpDocumentSource(
    MebiCoreDbContext db,
    IFileService fileService,
    ILogger<AccountingMcpDocumentSource> logger) : IMcpDocumentSource
{
    public string SourceKey => "accounting";

    public bool CanAccess(McpCallerPermissions caller) =>
        caller.Has(Permissions.Ai.ReadAccountingDocument) &&
        caller.Has(Permissions.AccountingDocument.ReadAll);

    public async Task<List<McpDocumentSummary>> ListAsync(
        McpCallerPermissions caller,
        McpDocumentListFilter filter,
        CancellationToken cancellationToken)
    {
        if (!CanAccess(caller) || filter.ProjectId.HasValue || filter.Kind.HasValue)
            return [];

        var query = db.AccountingDocuments.AsNoTracking()
            .Include(d => d.Category)
            .Include(d => d.FileAttachment)
            .Include(d => d.ParentDocument)
            .Where(d => d.AllowAiRead
                && (d.ParentDocument == null || d.ParentDocument.AllowAiRead));

        if (filter.Year.HasValue)
            query = query.Where(d => d.Year == filter.Year.Value);

        if (!string.IsNullOrWhiteSpace(filter.Folder))
        {
            var folderTerm = $"%{filter.Folder.Trim()}%";
            query = query.Where(d =>
                EF.Functions.ILike(d.Category.Code, folderTerm) ||
                EF.Functions.ILike(d.Category.Name, folderTerm));
        }

        if (!string.IsNullOrWhiteSpace(filter.FileType))
        {
            var extSuffix = "." + filter.FileType.Trim().TrimStart('.').ToLowerInvariant();
            query = query.Where(d => d.FileAttachment.FileName.ToLower().EndsWith(extSuffix));
        }

        if (!string.IsNullOrWhiteSpace(filter.Search))
        {
            var term = $"%{filter.Search.Trim()}%";
            query = query.Where(d =>
                EF.Functions.ILike(d.Title, term) ||
                (d.PeriodLabel != null && EF.Functions.ILike(d.PeriodLabel, term)) ||
                EF.Functions.ILike(d.FileAttachment.FileName, term) ||
                EF.Functions.ILike(d.Category.Name, term));
        }

        var rows = await query
            .OrderByDescending(d => d.Year)
            .ThenByDescending(d => d.DocumentDate)
            .ThenByDescending(d => d.Id)
            .Take(Math.Clamp(filter.Limit, 1, 50))
            .ToListAsync(cancellationToken);

        return rows.Select(d =>
        {
            var ext = Path.GetExtension(d.FileAttachment.FileName).TrimStart('.').ToUpperInvariant();
            var folderPath = d.ParentDocument is not null
                ? $"Kế toán / {d.Year} / {d.Category.Name} / {d.ParentDocument.Title}"
                : $"Kế toán / {d.Year} / {d.Category.Name}";
            return new McpDocumentSummary(
                Source: SourceKey,
                DocumentId: d.Id,
                Title: d.Title,
                Summary: d.PeriodLabel,
                FolderPath: folderPath,
                FileName: d.FileAttachment.FileName,
                FileType: string.IsNullOrWhiteSpace(ext) ? "PDF" : ext,
                ContentType: string.IsNullOrWhiteSpace(d.FileAttachment.ContentType) ? "application/pdf" : d.FileAttachment.ContentType,
                SizeBytes: d.FileAttachment.Size,
                UpdatedAt: d.LastModifiedAt ?? d.CreatedAt,
                Metadata: new Dictionary<string, object?>
                {
                    ["year"] = d.Year,
                    ["categoryCode"] = d.Category.Code,
                    ["categoryName"] = d.Category.Name,
                    ["parentDocumentId"] = d.ParentDocumentId,
                    ["parentTitle"] = d.ParentDocument?.Title,
                    ["periodLabel"] = d.PeriodLabel,
                    ["documentDate"] = d.DocumentDate.ToString("yyyy-MM-dd"),
                    ["status"] = d.Status.ToString()
                });
        }).ToList();
    }

    public async Task<McpDocumentFileMetadata?> GetFileMetadataAsync(
        McpCallerPermissions caller,
        ulong documentId,
        CancellationToken cancellationToken)
    {
        if (!CanAccess(caller))
            return null;

        var doc = await db.AccountingDocuments.AsNoTracking()
            .Include(d => d.FileAttachment)
            .Include(d => d.ParentDocument)
            .FirstOrDefaultAsync(d => d.Id == documentId
                && d.AllowAiRead
                && (d.ParentDocument == null || d.ParentDocument.AllowAiRead), cancellationToken);
        if (doc is null)
            return null;

        return new McpDocumentFileMetadata(
            SourceKey,
            doc.Id,
            doc.FileAttachment.FileName,
            string.IsNullOrWhiteSpace(doc.FileAttachment.ContentType) ? "application/pdf" : doc.FileAttachment.ContentType,
            doc.FileAttachment.Size);
    }

    public async Task<McpDocumentStreamResult?> OpenFileStreamAsync(
        ulong documentId,
        CancellationToken cancellationToken)
    {
        var doc = await db.AccountingDocuments.AsNoTracking()
            .Include(d => d.FileAttachment)
            .Include(d => d.ParentDocument)
            .FirstOrDefaultAsync(d => d.Id == documentId
                && d.AllowAiRead
                && (d.ParentDocument == null || d.ParentDocument.AllowAiRead), cancellationToken);
        if (doc is null)
        {
            logger.LogFileUnavailable(SourceKey, documentId, "the record was not found or is closed to AI");
            return null;
        }

        if (doc.FileAttachment.AccessScope != FileAccessScope.ACCOUNTING_PRIVATE)
        {
            logger.LogFileUnavailable(SourceKey, documentId, $"the file access scope is {doc.FileAttachment.AccessScope}, expected ACCOUNTING_PRIVATE");
            return null;
        }

        var stream = await fileService.GetFileStreamAsync(doc.FileAttachment, cancellationToken);
        if (ReferenceEquals(stream, Stream.Null))
        {
            logger.LogFileUnavailable(SourceKey, documentId, $"no file in {doc.FileAttachment.StorageType} storage at {doc.FileAttachment.FilePath}");
            return null;
        }

        return new McpDocumentStreamResult(
            stream,
            doc.FileAttachment.FileName,
            string.IsNullOrWhiteSpace(doc.FileAttachment.ContentType) ? "application/pdf" : doc.FileAttachment.ContentType,
            doc.FileAttachment.Size);
    }
}
