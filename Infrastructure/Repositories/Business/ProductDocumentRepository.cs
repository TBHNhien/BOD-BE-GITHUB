using Application.Interfaces.Persistence;
using Application.Interfaces.Repositories.Business;
using Domain.Entities.Business;
using Domain.Entities.System;
using Domain.Enums;
using Infrastructure.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;

namespace Infrastructure.Repositories.Business;

public class ProductDocumentRepository(IDbContextResolver dbContextResolver, MebiCoreDbContext db)
    : BaseRepository<ProductDocument>(dbContextResolver), IProductDocumentRepository
{
    public Task<bool> UserExistsAsync(ulong userId, CancellationToken cancellationToken = default) =>
        db.AppUsers.AsNoTracking().AnyAsync(u => u.Id == userId, cancellationToken);

    public Task<ProductDocumentUploadBatch?> GetUploadBatchAsync(
        ulong productId, Guid operationId, CancellationToken cancellationToken = default) =>
        db.ProductDocumentUploadBatches
            .AsNoTracking()
            .FirstOrDefaultAsync(b => b.ProductId == productId && b.OperationId == operationId, cancellationToken);

    public void AddUploadBatch(ProductDocumentUploadBatch batch) =>
        db.ProductDocumentUploadBatches.Add(batch);

    public Task<FileAttachment?> GetProductFileAsync(
        ulong productId, ulong fileId, CancellationToken cancellationToken = default) =>
        db.FileAttachments
            .AsNoTracking()
            .FirstOrDefaultAsync(
                f => f.Id == fileId
                    && f.OwnerProductId == productId
                    && f.AccessScope == FileAccessScope.PRODUCT_PRIVATE
                    && f.StorageType == StorageTypeEnum.ProductPrivate,
                cancellationToken);

    public Task<bool> IsFileAttachedAsync(
        ulong productId, ulong fileId, ulong? excludeDocumentId = null, CancellationToken cancellationToken = default) =>
        db.ProductDocuments
            .AsNoTracking()
            .AnyAsync(
                d => d.ProductId == productId
                    && d.FileAttachmentId == fileId
                    && (!excludeDocumentId.HasValue || d.Id != excludeDocumentId.Value),
                cancellationToken);

    public Task<List<ProductDocument>> GetDocumentsWithFileAsync(
        ulong productId, ProductDocumentType? type = null, CancellationToken cancellationToken = default)
    {
        var query = db.ProductDocuments
            .AsNoTracking()
            .Include(d => d.File)
            .Where(d => d.ProductId == productId);

        if (type.HasValue)
            query = query.Where(d => d.Type == type.Value);

        return query
            .OrderByDescending(d => d.DocumentDate)
            .ThenByDescending(d => d.CreatedAt)
            .ThenByDescending(d => d.Id)
            .ToListAsync(cancellationToken);
    }

    public Task<ProductDocument?> GetDocumentWithFileAsync(
        ulong productId, ulong documentId, bool asNoTracking = true, CancellationToken cancellationToken = default)
    {
        var query = db.ProductDocuments.Include(d => d.File).AsQueryable();
        if (asNoTracking)
            query = query.AsNoTracking();

        return query.FirstOrDefaultAsync(d => d.ProductId == productId && d.Id == documentId, cancellationToken);
    }

    public async Task<List<ProductDocument>> GetSoftDeletedDocumentsWithFileBeforeAsync(
        DateTime cutoffUtc,
        int batchSize,
        CancellationToken cancellationToken = default)
    {
        using var scope = db.DisableSoftDelete();
        return await db.ProductDocuments
            .AsNoTracking()
            .Include(x => x.File)
            .Where(x => x.DeletedAt != null && x.DeletedAt <= cutoffUtc)
            .OrderBy(x => x.DeletedAt)
            .ThenBy(x => x.Id)
            .Take(batchSize)
            .ToListAsync(cancellationToken);
    }

    public async Task<bool> HasOtherProductDocumentReferenceAsync(
        ulong fileAttachmentId,
        ulong excludeDocumentId,
        CancellationToken cancellationToken = default)
    {
        using var scope = db.DisableSoftDelete();
        return await db.ProductDocuments
            .AsNoTracking()
            .AnyAsync(x => x.FileAttachmentId == fileAttachmentId && x.Id != excludeDocumentId, cancellationToken);
    }

    public async Task PurgeSoftDeletedDocumentAsync(
        ulong documentId,
        ulong fileAttachmentId,
        bool deleteFileAttachment,
        CancellationToken cancellationToken = default)
    {
        using var scope = db.DisableSoftDelete();
        await db.ProductDocuments
            .Where(x => x.Id == documentId && x.DeletedAt != null)
            .ExecuteDeleteAsync(cancellationToken);

        if (deleteFileAttachment)
        {
            await db.FileAttachments
                .Where(x => x.Id == fileAttachmentId)
                .ExecuteDeleteAsync(cancellationToken);
        }
    }
}
