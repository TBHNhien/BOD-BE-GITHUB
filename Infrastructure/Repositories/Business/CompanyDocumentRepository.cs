using System.Text;
using Application.Common.Helpers;
using Application.Interfaces.Paginate;
using Application.Interfaces.Repositories.Business;
using Domain.Entities.Business;
using Domain.Enums;
using Infrastructure.EntityFrameworkCore;
using Infrastructure.Paginate;
using Microsoft.EntityFrameworkCore;

namespace Infrastructure.Repositories.Business;

public class CompanyDocumentRepository(IDbContextResolver dbContextResolver)
    : BaseRepository<CompanyDocument>(dbContextResolver), ICompanyDocumentRepository
{
    public async Task<CompanyDocument?> GetWithDetailsAsync(ulong id, CancellationToken cancellationToken = default)
    {
        var dbContext = GetDbContext();
        return await dbContext.CompanyDocuments
            .AsNoTracking()
            .Include(x => x.Folder)
            .Include(x => x.FileAttachment)
            .FirstOrDefaultAsync(x => x.Id == id, cancellationToken);
    }

    public async Task<CompanyDocument?> GetForUpdateWithFileAsync(ulong id, CancellationToken cancellationToken = default)
    {
        var dbContext = GetDbContext();
        return await dbContext.CompanyDocuments
            .Include(x => x.Folder)
            .Include(x => x.FileAttachment)
            .FirstOrDefaultAsync(x => x.Id == id, cancellationToken);
    }

    public async Task<CompanyDocument?> FindManualByFolderAndFileNameForUpdateAsync(
        ulong folderId,
        string fileName,
        CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(fileName))
            return null;

        var trimmed = fileName.Trim();
        var nfcLower = trimmed.Normalize(NormalizationForm.FormC).ToLowerInvariant();
        var nfdLower = trimmed.Normalize(NormalizationForm.FormD).ToLowerInvariant();

        var dbContext = GetDbContext();
        return await dbContext.CompanyDocuments
            .Include(x => x.Folder)
            .Include(x => x.FileAttachment)
            .Where(x => x.FolderId == folderId
                && x.Source == DocumentSource.MANUAL
                && (x.FileName.ToLower() == nfcLower || x.FileName.ToLower() == nfdLower))
            .OrderByDescending(x => x.LastModifiedAt ?? x.CreatedAt)
            .ThenByDescending(x => x.Id)
            .FirstOrDefaultAsync(cancellationToken);
    }

    public async Task<List<CompanyDocument>> GetTrackedSharePointDocumentsAsync(CancellationToken cancellationToken = default)
    {
        var dbContext = GetDbContext();
        return await dbContext.CompanyDocuments
            .Where(x => x.Source == DocumentSource.SHAREPOINT && x.ExternalItemId != null)
            .ToListAsync(cancellationToken);
    }

    public void DetachRange(IEnumerable<CompanyDocument> entities)
    {
        var dbContext = GetDbContext();
        foreach (var entity in entities)
        {
            dbContext.Entry(entity).State = EntityState.Detached;
        }
    }

    public async Task<Dictionary<ulong, int>> GetAccessibleDocumentCountsByFolderAsync(
        DocumentAccessLevel[] allowedLevels,
        bool? isActive,
        bool excludeSharePoint = false,
        DocumentLanguageFilter? languageFilter = null,
        CancellationToken cancellationToken = default)
    {
        var dbContext = GetDbContext();
        var query = dbContext.CompanyDocuments
            .AsNoTracking()
            .Where(x => allowedLevels.Contains(x.AccessLevel));

        if (excludeSharePoint)
            query = query.Where(x => x.Source != DocumentSource.SHAREPOINT);

        if (isActive.HasValue)
            query = query.Where(x => x.IsActive == isActive.Value);

        query = ApplyLanguageFilter(query, languageFilter);

        return await query
            .GroupBy(x => x.FolderId)
            .Select(g => new { FolderId = g.Key, Count = g.Count() })
            .ToDictionaryAsync(x => x.FolderId, x => x.Count, cancellationToken);
    }

    public async Task<IPaginate<CompanyDocument>> GetPagedAsync(
        IReadOnlyCollection<ulong> accessibleFolderIds,
        DocumentAccessLevel[] allowedLevels,
        string? search,
        string? fileType,
        DocumentAccessLevel? accessLevelFilter,
        bool? allowAiRead,
        DocumentSource? source,
        bool? isActive,
        int page,
        int pageSize,
        string sortBy,
        string sortDir,
        bool excludeSharePoint = false,
        DocumentLanguageFilter? languageFilter = null,
        CancellationToken cancellationToken = default)
    {
        if (accessibleFolderIds.Count == 0 || (excludeSharePoint && source == DocumentSource.SHAREPOINT))
        {
            return new Paginate<CompanyDocument>
            {
                Page = page,
                Size = pageSize,
                Total = 0,
                TotalPages = 0,
                Items = []
            };
        }

        var dbContext = GetDbContext();
        IQueryable<CompanyDocument> query = dbContext.CompanyDocuments
            .AsNoTracking()
            .Include(x => x.Folder)
            .Include(x => x.FileAttachment)
            .Where(x => accessibleFolderIds.Contains(x.FolderId) && allowedLevels.Contains(x.AccessLevel));

        if (excludeSharePoint)
            query = query.Where(x => x.Source != DocumentSource.SHAREPOINT);

        if (!string.IsNullOrWhiteSpace(fileType))
        {
            var normalizedType = fileType.Trim().TrimStart('.').ToUpperInvariant();
            query = query.Where(x => x.FileType == normalizedType);
        }

        if (accessLevelFilter.HasValue)
            query = query.Where(x => x.AccessLevel == accessLevelFilter.Value);

        if (allowAiRead.HasValue)
            query = query.Where(x => x.AllowAiRead == allowAiRead.Value);

        if (source.HasValue)
            query = query.Where(x => x.Source == source.Value);

        if (isActive.HasValue)
            query = query.Where(x => x.IsActive == isActive.Value);

        query = ApplyLanguageFilter(query, languageFilter);

        var searchPredicate = SearchNormalizer.BuildVietnameseTextSearchPredicate<CompanyDocument>(
            search?.Trim(),
            x => x.Title,
            x => x.Summary,
            x => x.FileName);

        query = query.Where(searchPredicate);

        var total = await query.CountAsync(cancellationToken);

        var dir = sortDir?.Trim().ToLowerInvariant();
        var ordered = (sortBy?.Trim().ToLowerInvariant(), dir) switch
        {
            ("title", "asc") => query.OrderBy(x => x.Title),
            ("title", _) => query.OrderByDescending(x => x.Title),
            ("filetype", "asc") => query.OrderBy(x => x.FileType).ThenBy(x => x.Title),
            ("filetype", _) => query.OrderByDescending(x => x.FileType).ThenBy(x => x.Title),
            ("sortorder", "desc") => query.OrderByDescending(x => x.SortOrder).ThenBy(x => x.Title),
            ("sortorder", _) => query.OrderBy(x => x.SortOrder).ThenBy(x => x.Title),
            ("createdat", "asc") => query.OrderBy(x => x.CreatedAt == null).ThenBy(x => x.CreatedAt),
            ("createdat", _) => query.OrderBy(x => x.CreatedAt == null).ThenByDescending(x => x.CreatedAt),
            (_, "asc") => query.OrderBy(x => (x.ExternalLastModifiedAt ?? x.LastModifiedAt ?? x.CreatedAt) == null)
                .ThenBy(x => x.ExternalLastModifiedAt ?? x.LastModifiedAt ?? x.CreatedAt),
            _ => query.OrderBy(x => (x.ExternalLastModifiedAt ?? x.LastModifiedAt ?? x.CreatedAt) == null)
                .ThenByDescending(x => x.ExternalLastModifiedAt ?? x.LastModifiedAt ?? x.CreatedAt)
        };

        var items = await ordered
            .ThenByDescending(x => x.Id)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync(cancellationToken);

        return new Paginate<CompanyDocument>
        {
            Page = page,
            Size = pageSize,
            Total = total,
            TotalPages = (int)Math.Ceiling(total / (double)pageSize),
            Items = items
        };
    }

    private static IQueryable<CompanyDocument> ApplyLanguageFilter(
        IQueryable<CompanyDocument> query,
        DocumentLanguageFilter? filter)
    {
        if (filter == null)
            return query;

        var language = filter.Language;
        var folderIds = filter.FolderIds;
        return query.Where(x => x.Language == DocumentLanguage.NONE
            ? folderIds.Contains(x.FolderId)
            : x.Language == language);
    }

    public async Task<List<CompanyDocument>> GetSoftDeletedManualDocumentsWithFileBeforeAsync(
        DateTime cutoffUtc,
        int batchSize,
        CancellationToken cancellationToken = default)
    {
        var dbContext = GetDbContext();
        using var scope = dbContext.DisableSoftDelete();
        return await dbContext.CompanyDocuments
            .AsNoTracking()
            .Include(x => x.FileAttachment)
            .Where(x => x.DeletedAt != null
                && x.DeletedAt <= cutoffUtc
                && x.Source == DocumentSource.MANUAL
                && x.FileAttachmentId != null)
            .OrderBy(x => x.DeletedAt)
            .ThenBy(x => x.Id)
            .Take(batchSize)
            .ToListAsync(cancellationToken);
    }

    public async Task<bool> HasOtherCompanyDocumentReferenceAsync(
        ulong fileAttachmentId,
        ulong excludeDocumentId,
        CancellationToken cancellationToken = default)
    {
        var dbContext = GetDbContext();
        using var scope = dbContext.DisableSoftDelete();
        return await dbContext.CompanyDocuments
            .AsNoTracking()
            .AnyAsync(x => x.FileAttachmentId == fileAttachmentId && x.Id != excludeDocumentId, cancellationToken);
    }

    public async Task PurgeFileAttachmentFromSoftDeletedDocumentAsync(
        ulong documentId,
        ulong fileAttachmentId,
        bool deleteFileAttachment,
        CancellationToken cancellationToken = default)
    {
        var dbContext = GetDbContext();
        using var scope = dbContext.DisableSoftDelete();
        await dbContext.CompanyDocuments
            .Where(x => x.Id == documentId && x.DeletedAt != null)
            .ExecuteUpdateAsync(
                setters => setters.SetProperty(x => x.FileAttachmentId, (ulong?)null),
                cancellationToken);

        if (deleteFileAttachment)
        {
            await dbContext.FileAttachments
                .Where(x => x.Id == fileAttachmentId)
                .ExecuteDeleteAsync(cancellationToken);
        }
    }
}
