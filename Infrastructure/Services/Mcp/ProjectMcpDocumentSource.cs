using Application.Common.Constants;
using Application.Interfaces.Services;
using Application.Interfaces.Services.Mcp;
using Domain.Entities.Business;
using Domain.Enums;
using Infrastructure.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace Infrastructure.Services.Mcp;

public sealed class ProjectMcpDocumentSource(
    MebiCoreDbContext db,
    IFileService fileService,
    ILogger<ProjectMcpDocumentSource> logger) : IMcpDocumentSource
{
    public string SourceKey => "project";

    public bool CanAccess(McpCallerPermissions caller) =>
        caller.Has(Permissions.Project.Read) &&
        (caller.Has(Permissions.Ai.ReadProjectContract) || caller.Has(Permissions.Ai.ReadProjectDelivery));

    public async Task<List<McpDocumentSummary>> ListAsync(
        McpCallerPermissions caller,
        McpDocumentListFilter filter,
        CancellationToken cancellationToken)
    {
        if (!CanAccess(caller) || filter.Kind.HasValue)
            return [];

        var allowedTypes = GetAllowedTypes(caller);
        if (allowedTypes.Count == 0)
            return [];

        var canReadAllProjects = caller.Has(Permissions.Ai.ReadAllProjects);
        var query = db.ProjectDocuments.AsNoTracking()
            .Include(d => d.Project)
            .Include(d => d.File)
            .Where(d => d.AllowAiRead
                && d.Project.DeletedAt == null
                && allowedTypes.Contains(d.Type));

        if (!canReadAllProjects)
        {
            query = query.Where(d =>
                d.Project.ManagerUserId == caller.UserId ||
                d.Project.SalesAccounts.Any(s => s.UserId == caller.UserId));
        }

        if (filter.ProjectId.HasValue)
            query = query.Where(d => d.ProjectId == filter.ProjectId.Value);

        if (!string.IsNullOrWhiteSpace(filter.Folder))
        {
            var folderTerm = $"%{filter.Folder.Trim()}%";
            query = query.Where(d =>
                EF.Functions.ILike(d.Project.Code, folderTerm) ||
                EF.Functions.ILike(d.Project.Name, folderTerm));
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
                EF.Functions.ILike(d.Project.Name, term) ||
                EF.Functions.ILike(d.Project.Code, term));
        }

        var rows = await query
            .OrderByDescending(d => d.LastModifiedAt ?? d.CreatedAt)
            .ThenByDescending(d => d.Id)
            .Take(Math.Clamp(filter.Limit, 1, 50))
            .ToListAsync(cancellationToken);

        return rows.Select(d =>
        {
            var ext = Path.GetExtension(d.File.FileName).TrimStart('.').ToUpperInvariant();
            return new McpDocumentSummary(
                Source: SourceKey,
                DocumentId: d.Id,
                Title: d.DisplayName,
                Summary: d.Notes,
                FolderPath: $"Dự án / {d.Project.Code} - {d.Project.Name} / {d.Type}",
                FileName: d.File.FileName,
                FileType: string.IsNullOrWhiteSpace(ext) ? "FILE" : ext,
                ContentType: string.IsNullOrWhiteSpace(d.File.ContentType) ? "application/octet-stream" : d.File.ContentType,
                SizeBytes: d.File.Size,
                UpdatedAt: d.LastModifiedAt ?? d.CreatedAt,
                Metadata: new Dictionary<string, object?>
                {
                    ["projectId"] = d.ProjectId,
                    ["projectCode"] = d.Project.Code,
                    ["projectName"] = d.Project.Name,
                    ["documentType"] = d.Type.ToString(),
                    ["documentDate"] = d.DocumentDate?.ToString("yyyy-MM-dd")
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

        var allowedTypes = GetAllowedTypes(caller);
        var canReadAllProjects = caller.Has(Permissions.Ai.ReadAllProjects);

        var query = db.ProjectDocuments.AsNoTracking()
            .Include(d => d.Project)
            .Include(d => d.File)
            .Where(d => d.Id == documentId
                && d.AllowAiRead
                && d.Project.DeletedAt == null
                && allowedTypes.Contains(d.Type));

        if (!canReadAllProjects)
        {
            query = query.Where(d =>
                d.Project.ManagerUserId == caller.UserId ||
                d.Project.SalesAccounts.Any(s => s.UserId == caller.UserId));
        }

        var doc = await query.FirstOrDefaultAsync(cancellationToken);
        if (doc is null)
            return null;

        return new McpDocumentFileMetadata(
            SourceKey,
            doc.Id,
            doc.File.FileName,
            string.IsNullOrWhiteSpace(doc.File.ContentType) ? "application/octet-stream" : doc.File.ContentType,
            doc.File.Size);
    }

    public async Task<McpDocumentStreamResult?> OpenFileStreamAsync(
        ulong documentId,
        CancellationToken cancellationToken)
    {
        var doc = await db.ProjectDocuments.AsNoTracking()
            .Include(d => d.Project)
            .Include(d => d.File)
            .FirstOrDefaultAsync(
                d => d.Id == documentId && d.AllowAiRead && d.Project.DeletedAt == null,
                cancellationToken);
        if (doc is null)
        {
            logger.LogFileUnavailable(SourceKey, documentId, "the record was not found or is closed to AI");
            return null;
        }

        if (doc.File.AccessScope != FileAccessScope.PROJECT_PRIVATE)
        {
            logger.LogFileUnavailable(SourceKey, documentId, $"the file access scope is {doc.File.AccessScope}, expected PROJECT_PRIVATE");
            return null;
        }

        var stream = await fileService.GetFileStreamAsync(doc.File, cancellationToken);
        if (ReferenceEquals(stream, Stream.Null))
        {
            logger.LogFileUnavailable(SourceKey, documentId, $"no file in {doc.File.StorageType} storage at {doc.File.FilePath}");
            return null;
        }

        return new McpDocumentStreamResult(
            stream,
            doc.File.FileName,
            string.IsNullOrWhiteSpace(doc.File.ContentType) ? "application/octet-stream" : doc.File.ContentType,
            doc.File.Size);
    }

    private static List<ProjectDocumentType> GetAllowedTypes(McpCallerPermissions caller)
    {
        var types = new List<ProjectDocumentType>(4);
        if (caller.Has(Permissions.Ai.ReadProjectContract))
        {
            types.Add(ProjectDocumentType.CONTRACT);
            types.Add(ProjectDocumentType.ADDENDUM);
        }
        if (caller.Has(Permissions.Ai.ReadProjectDelivery))
        {
            types.Add(ProjectDocumentType.SOW);
            types.Add(ProjectDocumentType.ACCEPTANCE);
        }
        return types;
    }
}
