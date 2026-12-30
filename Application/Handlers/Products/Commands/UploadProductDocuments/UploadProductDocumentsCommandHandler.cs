using System.Net;
using System.Security.Cryptography;
using System.Text;
using Application.Common.Constants;
using Application.Common.Helpers;
using Application.Common.Models;
using Application.Handlers.Products.DTOs;
using Application.Interfaces.Persistence;
using Application.Interfaces.Repositories.Business;
using Application.Interfaces.Repositories.System;
using Application.Interfaces.Services;
using Domain.Entities.Business;
using Domain.Entities.System;
using Domain.Enums;
using MediatR;
using Microsoft.Extensions.Logging;

namespace Application.Handlers.Products.Commands.UploadProductDocuments;

public class UploadProductDocumentsCommandHandler(
    IProductRepository products,
    IProductDocumentRepository productDocuments,
    IFileAttachmentRepository files,
    IFileService storage,
    ICurrentUserService currentUser,
    IDateTimeService clock,
    IUnitOfWork uow,
    ILogger<UploadProductDocumentsCommandHandler> logger)
    : IRequestHandler<UploadProductDocumentsCommand, AppResponse<ProductDocumentUploadResponse>>
{
    public async Task<AppResponse<ProductDocumentUploadResponse>> Handle(
        UploadProductDocumentsCommand request, CancellationToken cancellationToken)
    {
        var uploaded = new List<FileAttachment>();
        try
        {
            using var hash = IncrementalHash.CreateHash(HashAlgorithmName.SHA256);
            foreach (var file in request.Files)
            {
                await using var source = file.OpenReadStream();
                var contentHash = await SHA256.HashDataAsync(source, cancellationToken);
                hash.AppendData(Encoding.UTF8.GetBytes(
                    System.Text.Json.JsonSerializer.Serialize(new { file.FileName, file.Length, file.ContentType })));
                hash.AppendData(contentHash);
            }
            var payloadHash = Convert.ToHexString(hash.GetHashAndReset());

            if (currentUser.UserId is not { } actor || !await productDocuments.UserExistsAsync(actor, cancellationToken))
                return AppResponse<ProductDocumentUploadResponse>.Fail(
                    MessageConstants.ProjectDossier.UpdaterNotIdentified, statusCode: HttpStatusCode.Unauthorized);

            var existingProduct = await products.FirstOrDefaultAsync(
                predicate: p => p.Id == request.ProductId,
                asNoTracking: true,
                cancellationToken: cancellationToken);
            if (existingProduct == null)
                return AppResponse<ProductDocumentUploadResponse>.Fail(
                    MessageConstants.Product.NotFound, statusCode: HttpStatusCode.NotFound);

            var existingBatch = await productDocuments.GetUploadBatchAsync(existingProduct.Id, request.OperationId, cancellationToken);
            if (existingBatch != null)
            {
                if (existingBatch.CreatedByUserId != actor)
                    return AppResponse<ProductDocumentUploadResponse>.Fail(
                        MessageConstants.Http.PermissionRequired, statusCode: HttpStatusCode.Forbidden);
                if (existingBatch.PayloadHash != payloadHash)
                    return AppResponse<ProductDocumentUploadResponse>.Fail(
                        MessageConstants.ProjectDossier.UploadOperationConflict, statusCode: HttpStatusCode.Conflict);

                var ids = existingBatch.FileIds.Select(x => checked((ulong)x)).ToArray();
                var existingFiles = await files.GetAllAsync(
                    predicate: f => ids.Contains(f.Id) && f.OwnerProductId == existingProduct.Id,
                    asNoTracking: true,
                    cancellationToken: cancellationToken);
                return AppResponse<ProductDocumentUploadResponse>.Success(
                    new(existingFiles.Select(f => ProductDocumentMapper.ToFileResponse(existingProduct.Id, f)).ToList()));
            }

            // Upload private files outside DB transaction so storage I/O never holds DB locks.
            foreach (var file in request.Files)
            {
                await using var stream = file.OpenReadStream();
                var contentType = OfficeUploadValidation.GetContentType(file.FileName, includePresentations: true)
                    ?? (string.Equals(Path.GetExtension(file.FileName.Trim()), ".mp4", StringComparison.OrdinalIgnoreCase)
                        ? "video/mp4"
                        : file.ContentType);
                var uploadedFile = await storage.UploadFileAsync(
                    stream,
                    Path.GetFileName(file.FileName),
                    contentType,
                    StorageTypeEnum.ProductPrivate,
                    cancellationToken: cancellationToken);
                uploadedFile.AccessScope = FileAccessScope.PRODUCT_PRIVATE;
                uploadedFile.OwnerProductId = existingProduct.Id;
                uploadedFile.OwnerProjectId = null;
                uploaded.Add(uploadedFile);
            }

            var reusedExistingBatch = false;
            var response = await uow.ExecuteInTransactionAsync(async ct =>
            {
                var product = await products.GetForUpdateAsync(request.ProductId, includeIndustries: false, ct);
                if (product == null)
                    return AppResponse<ProductDocumentUploadResponse>.Fail(
                        MessageConstants.Product.NotFound, statusCode: HttpStatusCode.NotFound);

                if (!await productDocuments.UserExistsAsync(actor, ct))
                    return AppResponse<ProductDocumentUploadResponse>.Fail(
                        MessageConstants.ProjectDossier.UpdaterNotIdentified, statusCode: HttpStatusCode.Unauthorized);

                var batch = await productDocuments.GetUploadBatchAsync(product.Id, request.OperationId, ct);
                if (batch != null)
                {
                    if (batch.CreatedByUserId != actor)
                        return AppResponse<ProductDocumentUploadResponse>.Fail(
                            MessageConstants.Http.PermissionRequired, statusCode: HttpStatusCode.Forbidden);
                    if (batch.PayloadHash != payloadHash)
                        return AppResponse<ProductDocumentUploadResponse>.Fail(
                            MessageConstants.ProjectDossier.UploadOperationConflict, statusCode: HttpStatusCode.Conflict);

                    var ids = batch.FileIds.Select(x => checked((ulong)x)).ToArray();
                    var existingFiles = await files.GetAllAsync(
                        predicate: f => ids.Contains(f.Id) && f.OwnerProductId == product.Id,
                        asNoTracking: true,
                        cancellationToken: ct);
                    reusedExistingBatch = true;
                    return AppResponse<ProductDocumentUploadResponse>.Success(
                        new(existingFiles.Select(f => ProductDocumentMapper.ToFileResponse(product.Id, f)).ToList()));
                }

                files.AddRange(uploaded);
                await files.SaveChangesAsync(ct);

                productDocuments.AddUploadBatch(new ProductDocumentUploadBatch
                {
                    ProductId = product.Id,
                    OperationId = request.OperationId,
                    PayloadHash = payloadHash,
                    FileIds = uploaded.Select(f => checked((long)f.Id)).ToArray(),
                    CreatedByUserId = actor,
                    RecordedAt = clock.UtcNow
                });

                var fileResponses = uploaded
                    .Select(f => ProductDocumentMapper.ToFileResponse(product.Id, f))
                    .ToList();
                return AppResponse<ProductDocumentUploadResponse>.Success(
                    new(fileResponses), statusCode: HttpStatusCode.Created);
            }, cancellationToken: cancellationToken);

            if (!response.Result || reusedExistingBatch)
                await TryCleanupUploadedFilesAsync(uploaded);

            return response;
        }
        catch (Exception ex)
        {
            await TryCleanupUploadedFilesAsync(uploaded);
            if (ex is not OperationCanceledException)
                logger.LogError(ex, "Upload product documents failed for product {ProductId}", request.ProductId);
            throw;
        }
    }

    private async Task TryCleanupUploadedFilesAsync(List<FileAttachment> uploaded)
    {
        foreach (var file in uploaded)
        {
            try
            {
                await storage.DeleteFileAsync(file, CancellationToken.None);
            }
            catch (Exception cleanupEx)
            {
                logger.LogWarning(cleanupEx, "Failed to cleanup staged private product file {FilePath}", file.FilePath);
            }
        }
    }
}
