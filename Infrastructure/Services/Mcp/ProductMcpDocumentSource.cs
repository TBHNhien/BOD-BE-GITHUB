using Application.Common.Constants;
using Application.Interfaces.Services;
using Application.Interfaces.Services.Mcp;
using Domain.Entities.Business;
using Domain.Entities.System;
using Domain.Enums;
using Infrastructure.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace Infrastructure.Services.Mcp;

/// <summary>The documents uploaded to a product (a subsystem the company sells): its introduction and contract templates.</summary>
public sealed class ProductMcpDocumentSource(
    MebiCoreDbContext db,
    IFileService fileService,
    ILogger<ProductMcpDocumentSource> logger) : IMcpDocumentSource
{
    internal const string Key = "product";

    public string SourceKey => Key;

    public bool CanAccess(McpCallerPermissions caller) => MayRead(caller);

    internal static bool MayRead(McpCallerPermissions caller) =>
        caller.Has(Permissions.Ai.ReadCompanyDocument) && caller.Has(Permissions.Product.Read);

    /// <summary>The product documents open to AI, for the lists, the single files and the solution catalog alike.</summary>
    internal static IQueryable<ProductDocument> OpenToAi(MebiCoreDbContext db) =>
        db.ProductDocuments.AsNoTracking()
            .Where(d => d.AllowAiRead
                && d.Product.DeletedAt == null
                && d.File.AccessScope == FileAccessScope.PRODUCT_PRIVATE);

    /// <summary>The dashboard's own download route. It checks the reader's permission again.</summary>
    internal static string DownloadPath(ulong productId, ulong fileId) =>
        $"/api/products/{productId}/document-files/{fileId}/download";

    internal static string FileTypeOf(string fileName) =>
        Path.GetExtension(fileName).TrimStart('.').ToUpperInvariant() is { Length: > 0 } extension ? extension : "FILE";

    public async Task<List<McpDocumentSummary>> ListAsync(
        McpCallerPermissions caller,
        McpDocumentListFilter filter,
        CancellationToken cancellationToken)
    {
        if (!CanAccess(caller) || filter.ProjectId.HasValue || filter.Kind.HasValue)
            return [];

        var query = OpenToAi(db);

        if (!string.IsNullOrWhiteSpace(filter.Folder))
        {
            var folderTerm = $"%{filter.Folder.Trim()}%";
            query = query.Where(d =>
                EF.Functions.ILike(d.Product.Code, folderTerm) ||
                EF.Functions.ILike(d.Product.Name, folderTerm));
        }

        if (!string.IsNullOrWhiteSpace(filter.FileType))
        {
            var extSuffix = "." + filter.FileType.Trim().TrimStart('.').ToLowerInvariant();
            query = query.Where(d => d.File.FileName.ToLower().EndsWith(extSuffix));
        }

        if (!string.IsNullOrWhiteSpace(filter.Search))
        {
            var term = $"%{filter.Search.Trim()}%";
            query = query.Where(d =>
                EF.Functions.ILike(d.DisplayName, term) ||
                (d.Notes != null && EF.Functions.ILike(d.Notes, term)) ||
                EF.Functions.ILike(d.File.FileName, term) ||
                EF.Functions.ILike(d.Product.Name, term) ||
                EF.Functions.ILike(d.Product.Code, term));
        }

        var rows = await query
            .Include(d => d.Product)
            .Include(d => d.File)
            .OrderByDescending(d => d.LastModifiedAt ?? d.CreatedAt)
            .ThenByDescending(d => d.Id)
            .Take(Math.Clamp(filter.Limit, 1, 50))
            .ToListAsync(cancellationToken);

        return rows.Select(d => new McpDocumentSummary(
            Source: SourceKey,
            DocumentId: d.Id,
            Title: d.DisplayName,
            Summary: d.Notes,
            FolderPath: $"Sản phẩm / {d.Product.Code} - {d.Product.Name} / {d.Type}",
            FileName: d.File.FileName,
            FileType: FileTypeOf(d.File.FileName),
            ContentType: ContentTypeOf(d.File),
            SizeBytes: d.File.Size,
            UpdatedAt: d.LastModifiedAt ?? d.CreatedAt,
            Metadata: new Dictionary<string, object?>
            {
                ["productId"] = d.ProductId,
                ["productCode"] = d.Product.Code,
                ["productName"] = d.Product.Name,
                ["documentType"] = d.Type.ToString(),
                ["documentDate"] = d.DocumentDate?.ToString("yyyy-MM-dd"),
                ["webUrl"] = DownloadPath(d.ProductId, d.FileAttachmentId)
            })).ToList();
    }

    public async Task<McpDocumentFileMetadata?> GetFileMetadataAsync(
        McpCallerPermissions caller,
        ulong documentId,
        CancellationToken cancellationToken)
    {
        if (!CanAccess(caller))
            return null;

        var file = await OpenToAi(db)
            .Where(d => d.Id == documentId)
            .Select(d => d.File)
            .FirstOrDefaultAsync(cancellationToken);

        return file is null
            ? null
            : new McpDocumentFileMetadata(SourceKey, documentId, file.FileName, ContentTypeOf(file), file.Size);
    }

    public async Task<McpDocumentStreamResult?> OpenFileStreamAsync(
        ulong documentId,
        CancellationToken cancellationToken)
    {
        var file = await OpenToAi(db)
            .Where(d => d.Id == documentId)
            .Select(d => d.File)
            .FirstOrDefaultAsync(cancellationToken);
        if (file is null)
        {
            logger.LogFileUnavailable(SourceKey, documentId, "the record was not found, is closed to AI or has no private product file");
            return null;
        }

        var stream = await fileService.GetFileStreamAsync(file, cancellationToken);
        if (ReferenceEquals(stream, Stream.Null))
        {
            logger.LogFileUnavailable(SourceKey, documentId, $"no file in {file.StorageType} storage at {file.FilePath}");
            return null;
        }

        return new McpDocumentStreamResult(stream, file.FileName, ContentTypeOf(file), file.Size);
    }

    private static string ContentTypeOf(FileAttachment file) =>
        string.IsNullOrWhiteSpace(file.ContentType) ? "application/octet-stream" : file.ContentType;
}
