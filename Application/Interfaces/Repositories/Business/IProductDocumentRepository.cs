using Domain.Entities.Business;
using Domain.Entities.System;

namespace Application.Interfaces.Repositories.Business;

public interface IProductDocumentRepository : IBaseRepository<ProductDocument>
{
    Task<bool> UserExistsAsync(ulong userId, CancellationToken cancellationToken = default);
    Task<ProductDocumentUploadBatch?> GetUploadBatchAsync(ulong productId, Guid operationId, CancellationToken cancellationToken = default);
    void AddUploadBatch(ProductDocumentUploadBatch batch);
    Task<FileAttachment?> GetProductFileAsync(ulong productId, ulong fileId, CancellationToken cancellationToken = default);
    Task<bool> IsFileAttachedAsync(ulong productId, ulong fileId, ulong? excludeDocumentId = null, CancellationToken cancellationToken = default);
    Task<List<ProductDocument>> GetDocumentsWithFileAsync(ulong productId, ProductDocumentType? type = null, CancellationToken cancellationToken = default);
    Task<ProductDocument?> GetDocumentWithFileAsync(ulong productId, ulong documentId, bool asNoTracking = true, CancellationToken cancellationToken = default);
    Task<List<ProductDocument>> GetSoftDeletedDocumentsWithFileBeforeAsync(
        DateTime cutoffUtc,
        int batchSize,
        CancellationToken cancellationToken = default);
    Task<bool> HasOtherProductDocumentReferenceAsync(
        ulong fileAttachmentId,
        ulong excludeDocumentId,
        CancellationToken cancellationToken = default);
    Task PurgeSoftDeletedDocumentAsync(
        ulong documentId,
        ulong fileAttachmentId,
        bool deleteFileAttachment,
        CancellationToken cancellationToken = default);
}
