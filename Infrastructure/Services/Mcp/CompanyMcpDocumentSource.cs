using Application.Common.Constants;
using Application.Handlers.Documents.Helpers;
using Application.Interfaces.Services;
using Application.Interfaces.Services.Mcp;
using Domain.Entities.Business;
using Domain.Enums;
using Infrastructure.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace Infrastructure.Services.Mcp;

public sealed class CompanyMcpDocumentSource(
    MebiCoreDbContext db,
    IFileService fileService,
    ISharePointDocumentClient sharePointClient,
    ILogger<CompanyMcpDocumentSource> logger) : IMcpDocumentSource
{
    public string SourceKey => "company";

    public bool CanAccess(McpCallerPermissions caller) =>
        caller.Has(Permissions.Ai.ReadCompanyDocument) &&
        (caller.Has(Permissions.Document.ReadAll) || caller.Has(Permissions.Document.Read));

    public async Task<List<McpDocumentSummary>> ListAsync(
        McpCallerPermissions caller,
        McpDocumentListFilter filter,
        CancellationToken cancellationToken)
    {
        if (!CanAccess(caller) || filter.ProjectId.HasValue)
            return [];

        var isSharePointEnabled = await sharePointClient.IsUserEnabledAsync(cancellationToken);

        var allFolders = await db.DocumentFolders.AsNoTracking()
            .OrderBy(f => f.SortOrder).ThenBy(f => f.Name)
            .ToListAsync(cancellationToken);

        var folderById = allFolders.ToDictionary(f => f.Id);
        var folderPaths = BuildFolderPaths(allFolders, folderById);
        var accessibleFolderSet = DocumentAccessHelper.GetAccessibleFolderIds(
            allFolders, caller.MaxAccessLevel, activeOnly: true);

        var accessibleFolderIds = allFolders
            .Where(f => accessibleFolderSet.Contains(f.Id)
                && (isSharePointEnabled || f.Source != DocumentSource.SHAREPOINT))
            .Select(f => f.Id)
            .ToList();

        if (!string.IsNullOrWhiteSpace(filter.Folder))
        {
            var folderTerm = filter.Folder.Trim();
            accessibleFolderIds = accessibleFolderIds
                .Where(id => folderPaths.GetValueOrDefault(id, string.Empty)
                    .Contains(folderTerm, StringComparison.OrdinalIgnoreCase))
                .ToList();
        }

        if (filter.Kind == McpDocumentKind.Template)
        {
            accessibleFolderIds = accessibleFolderIds
                .Where(id => McpDocumentKinds.IsTemplateFolder(folderPaths.GetValueOrDefault(id)))
                .ToList();
        }

        if (accessibleFolderIds.Count == 0)
            return [];

        var allowedLevels = caller.MaxAccessLevel.GetAllowedLevels();
        var query = db.CompanyDocuments.AsNoTracking()
            .Where(d => d.IsActive
                && d.AllowAiRead
                && (isSharePointEnabled || d.Source != DocumentSource.SHAREPOINT)
                && accessibleFolderIds.Contains(d.FolderId)
                && allowedLevels.Contains(d.AccessLevel));

        if (!string.IsNullOrWhiteSpace(filter.FileType))
        {
            var ft = filter.FileType.Trim().TrimStart('.').ToUpperInvariant();
            query = query.Where(d => d.FileType.ToUpper() == ft);
        }

        if (filter.Kind is { } kind)
        {
            var endings = McpDocumentKinds.ExtensionsOf(kind).Select(e => "%" + e).ToArray();
            query = query.Where(d => endings.Any(e => EF.Functions.ILike(d.FileName, e)));
        }

        if (!string.IsNullOrWhiteSpace(filter.Search))
        {
            var term = $"%{filter.Search.Trim()}%";
            query = query.Where(d =>
                EF.Functions.ILike(d.Title, term) ||
                (d.Summary != null && EF.Functions.ILike(d.Summary, term)) ||
                EF.Functions.ILike(d.FileName, term));
        }

        var rows = await query
            .OrderByDescending(d => d.LastModifiedAt ?? d.CreatedAt)
            .ThenByDescending(d => d.Id)
            .Take(Math.Clamp(filter.Limit, 1, 50))
            .ToListAsync(cancellationToken);

        return rows.Select(d => new McpDocumentSummary(
            Source: SourceKey,
            DocumentId: d.Id,
            Title: d.Title,
            Summary: d.Summary,
            FolderPath: folderPaths.GetValueOrDefault(d.FolderId, string.Empty),
            FileName: d.FileName,
            FileType: d.FileType,
            ContentType: string.IsNullOrWhiteSpace(d.ContentType) ? "application/octet-stream" : d.ContentType,
            SizeBytes: d.FileSize,
            UpdatedAt: d.ExternalLastModifiedAt ?? d.LastModifiedAt ?? d.CreatedAt,
            Metadata: new Dictionary<string, object?>
            {
                ["storageOrigin"] = d.Source.ToString(),
                ["accessLevel"] = d.AccessLevel.ToString(),
                ["folderId"] = d.FolderId,
                ["webUrl"] = d.ExternalWebUrl
            })).ToList();
    }

    public async Task<McpDocumentFileMetadata?> GetFileMetadataAsync(
        McpCallerPermissions caller,
        ulong documentId,
        CancellationToken cancellationToken)
    {
        if (!CanAccess(caller))
            return null;

        var doc = await db.CompanyDocuments.AsNoTracking()
            .Include(d => d.FileAttachment)
            .FirstOrDefaultAsync(d => d.Id == documentId && d.IsActive && d.AllowAiRead, cancellationToken);
        if (doc is null)
            return null;

        var isSharePointEnabled = await sharePointClient.IsUserEnabledAsync(cancellationToken);
        if (doc.Source == DocumentSource.SHAREPOINT && !isSharePointEnabled)
            return null;

        var allFolders = await db.DocumentFolders.AsNoTracking().ToListAsync(cancellationToken);
        var folderById = allFolders.ToDictionary(f => f.Id);
        var accessibleFolderIds = DocumentAccessHelper.GetAccessibleFolderIds(
            allFolders, caller.MaxAccessLevel, activeOnly: true);

        if (!folderById.TryGetValue(doc.FolderId, out var folder)
            || (!isSharePointEnabled && folder.Source == DocumentSource.SHAREPOINT)
            || !accessibleFolderIds.Contains(doc.FolderId)
            || !caller.MaxAccessLevel.CanAccess(doc.AccessLevel))
            return null;

        var fileName = !string.IsNullOrWhiteSpace(doc.FileName)
            ? doc.FileName
            : (doc.FileAttachment?.FileName ?? $"document-{doc.Id}");
        var contentType = !string.IsNullOrWhiteSpace(doc.ContentType)
            ? doc.ContentType
            : (doc.FileAttachment?.ContentType ?? "application/octet-stream");
        var size = doc.FileSize > 0 ? doc.FileSize : (doc.FileAttachment?.Size ?? 0);

        var folderPath = BuildFolderPaths(allFolders, folderById).GetValueOrDefault(doc.FolderId);

        return new McpDocumentFileMetadata(SourceKey, doc.Id, fileName, contentType, size, McpDocumentKinds.Of(fileName, folderPath));
    }

    public async Task<McpDocumentStreamResult?> OpenFileStreamAsync(
        ulong documentId,
        CancellationToken cancellationToken)
    {
        var doc = await db.CompanyDocuments.AsNoTracking()
            .Include(d => d.FileAttachment)
            .FirstOrDefaultAsync(d => d.Id == documentId && d.IsActive && d.AllowAiRead, cancellationToken);
        if (doc is null)
        {
            logger.LogFileUnavailable(SourceKey, documentId, "the record was not found or is closed to AI");
            return null;
        }

        Stream stream;
        if (doc.Source == DocumentSource.SHAREPOINT)
        {
            if (!await sharePointClient.IsUserEnabledAsync(cancellationToken))
            {
                logger.LogFileUnavailable(SourceKey, documentId, "SharePoint sync is disabled by user");
                return null;
            }

            if (string.IsNullOrWhiteSpace(doc.ExternalDriveId) || string.IsNullOrWhiteSpace(doc.ExternalItemId))
            {
                logger.LogFileUnavailable(SourceKey, documentId, "the SharePoint drive or item ID is missing");
                return null;
            }

            if (!sharePointClient.IsConfigured())
            {
                logger.LogFileUnavailable(SourceKey, documentId, "SharePoint is not configured");
                return null;
            }

            stream = await sharePointClient.OpenFileStreamAsync(doc.ExternalDriveId, doc.ExternalItemId, cancellationToken);
        }
        else
        {
            if (doc.FileAttachment is null)
            {
                logger.LogFileUnavailable(SourceKey, documentId, "the record has no file attached");
                return null;
            }

            if (doc.FileAttachment.AccessScope != FileAccessScope.DOCUMENT_PRIVATE)
            {
                logger.LogFileUnavailable(SourceKey, documentId, $"the file access scope is {doc.FileAttachment.AccessScope}, expected DOCUMENT_PRIVATE");
                return null;
            }

            stream = await fileService.GetFileStreamAsync(doc.FileAttachment, cancellationToken);
        }

        if (ReferenceEquals(stream, Stream.Null))
        {
            logger.LogFileUnavailable(SourceKey, documentId, doc.Source == DocumentSource.SHAREPOINT
                ? "SharePoint returned no content"
                : $"no file in {doc.FileAttachment?.StorageType} storage at {doc.FileAttachment?.FilePath}");
            return null;
        }

        var fileName = !string.IsNullOrWhiteSpace(doc.FileName)
            ? doc.FileName
            : (doc.FileAttachment?.FileName ?? $"document-{doc.Id}");
        var contentType = !string.IsNullOrWhiteSpace(doc.ContentType)
            ? doc.ContentType
            : (doc.FileAttachment?.ContentType ?? "application/octet-stream");
        var size = doc.FileSize > 0 ? doc.FileSize : (doc.FileAttachment?.Size ?? 0);

        return new McpDocumentStreamResult(stream, fileName, contentType, size);
    }

    internal static Dictionary<ulong, string> BuildFolderPaths(
        List<DocumentFolder> folders,
        Dictionary<ulong, DocumentFolder> byId)
    {
        var result = new Dictionary<ulong, string>(folders.Count);
        foreach (var folder in folders)
        {
            var segments = new Stack<string>();
            var visited = new HashSet<ulong>();
            DocumentFolder? current = folder;
            while (current != null && visited.Add(current.Id))
            {
                segments.Push(current.Name);
                current = current.ParentId.HasValue && byId.TryGetValue(current.ParentId.Value, out var parent)
                    ? parent
                    : null;
            }
            result[folder.Id] = string.Join(" / ", segments);
        }
        return result;
    }
}
