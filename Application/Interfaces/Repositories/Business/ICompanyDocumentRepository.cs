using Application.Interfaces.Paginate;
using Domain.Entities.Business;
using Domain.Enums;

namespace Application.Interfaces.Repositories.Business;

public interface ICompanyDocumentRepository : IBaseRepository<CompanyDocument>
{
    Task<CompanyDocument?> GetWithDetailsAsync(ulong id, CancellationToken cancellationToken = default);
    Task<CompanyDocument?> GetForUpdateWithFileAsync(ulong id, CancellationToken cancellationToken = default);
    Task<CompanyDocument?> FindManualByFolderAndFileNameForUpdateAsync(ulong folderId, string fileName, CancellationToken cancellationToken = default);
    Task<List<CompanyDocument>> GetTrackedSharePointDocumentsAsync(CancellationToken cancellationToken = default);
    void DetachRange(IEnumerable<CompanyDocument> entities);
    Task<Dictionary<ulong, int>> GetAccessibleDocumentCountsByFolderAsync(
        DocumentAccessLevel[] allowedLevels,
        bool? isActive,
        bool excludeSharePoint = false,
        CancellationToken cancellationToken = default);
    Task<IPaginate<CompanyDocument>> GetPagedAsync(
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
        CancellationToken cancellationToken = default);
    Task<List<CompanyDocument>> GetSoftDeletedManualDocumentsWithFileBeforeAsync(
        DateTime cutoffUtc,
        int batchSize,
        CancellationToken cancellationToken = default);
    Task<bool> HasOtherCompanyDocumentReferenceAsync(
        ulong fileAttachmentId,
        ulong excludeDocumentId,
        CancellationToken cancellationToken = default);
    Task PurgeFileAttachmentFromSoftDeletedDocumentAsync(
        ulong documentId,
        ulong fileAttachmentId,
        bool deleteFileAttachment,
        CancellationToken cancellationToken = default);
}
