using System.Net;
using Application.Common.Constants;
using Application.Common.Models;
using Application.Handlers.Documents.Helpers;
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

namespace Application.Handlers.Products.Commands.ImportProductDocumentsFromCompany;

public class ImportProductDocumentsFromCompanyCommandHandler(
    IProductRepository products,
    IProductDocumentRepository productDocuments,
    ICompanyDocumentRepository companyDocuments,
    IDocumentFolderRepository documentFolders,
    IFileAttachmentRepository fileAttachments,
    IProductDocumentStorageService productStorage,
    ICurrentUserService currentUser,
    IUnitOfWork uow,
    ILogger<ImportProductDocumentsFromCompanyCommandHandler> logger)
    : IRequestHandler<ImportProductDocumentsFromCompanyCommand, AppResponse<List<ProductDocumentResponse>>>
{
    private const int MaxCopyConcurrency = 4;

    public async Task<AppResponse<List<ProductDocumentResponse>>> Handle(
        ImportProductDocumentsFromCompanyCommand request,
        CancellationToken cancellationToken)
    {
        if (!await products.AnyAsync(p => p.Id == request.ProductId, cancellationToken))
        {
            return AppResponse<List<ProductDocumentResponse>>.Fail(
                MessageConstants.Product.NotFound,
                statusCode: HttpStatusCode.NotFound);
        }

        var requestedIds = request.Items.Select(i => i.CompanyDocumentId).Distinct().ToList();
        var sourceDocs = await companyDocuments.GetAllAsync(
            predicate: d => requestedIds.Contains(d.Id),
            includes: [nameof(CompanyDocument.FileAttachment)],
            asNoTracking: true,
            cancellationToken: cancellationToken);

        var sourceDocMap = sourceDocs.ToDictionary(d => d.Id);
        var allFolders = await documentFolders.GetAllOrderedAsync(cancellationToken);
        var effectiveLevels = DocumentAccessHelper.ComputeEffectiveLevels(allFolders);
        var userMaxLevel = DocumentAccessHelper.GetUserMaxLevel(currentUser);

        var validatedItems = new List<(ImportProductDocumentsFromCompanyItem Item, CompanyDocument Source, FileAttachment SourceFile)>(request.Items.Count);
        foreach (var item in request.Items)
        {
            if (!sourceDocMap.TryGetValue(item.CompanyDocumentId, out var sourceDoc))
            {
                return AppResponse<List<ProductDocumentResponse>>.Fail(
                    MessageConstants.Document.NotFound,
                    statusCode: HttpStatusCode.NotFound);
            }

            if (sourceDoc.Source != DocumentSource.MANUAL)
            {
                return AppResponse<List<ProductDocumentResponse>>.Fail(
                    "Chỉ hỗ trợ chọn tài liệu nhập tay từ Kho Tài Liệu Công Ty, không hỗ trợ tài liệu SharePoint.",
                    statusCode: HttpStatusCode.BadRequest);
            }

            var folderEffectiveLevel = effectiveLevels.GetValueOrDefault(sourceDoc.FolderId, DocumentAccessLevel.ALL);
            var requiredLevel = (int)folderEffectiveLevel > (int)sourceDoc.AccessLevel
                ? folderEffectiveLevel
                : sourceDoc.AccessLevel;

            if (!userMaxLevel.CanAccess(requiredLevel))
            {
                return AppResponse<List<ProductDocumentResponse>>.Fail(
                    MessageConstants.Document.AccessDenied,
                    statusCode: HttpStatusCode.Forbidden);
            }

            var sourceFile = sourceDoc.FileAttachment;
            if (sourceFile == null
                || sourceFile.AccessScope != FileAccessScope.DOCUMENT_PRIVATE
                || string.IsNullOrWhiteSpace(sourceFile.FilePath))
            {
                return AppResponse<List<ProductDocumentResponse>>.Fail(
                    MessageConstants.ProjectDossier.FileContentNotFound,
                    statusCode: HttpStatusCode.NotFound);
            }

            validatedItems.Add((item, sourceDoc, sourceFile));
        }

        // Copy blobs outside the DB transaction so Azure/disk I/O never holds DB row locks.
        var copiedKeys = new string?[validatedItems.Count];
        using var semaphore = new SemaphoreSlim(MaxCopyConcurrency);
        try
        {
            var copyTasks = validatedItems.Select(async (entry, index) =>
            {
                await semaphore.WaitAsync(cancellationToken);
                try
                {
                    var fileName = !string.IsNullOrWhiteSpace(entry.Source.FileName)
                        ? entry.Source.FileName
                        : entry.SourceFile.FileName;
                    var contentType = !string.IsNullOrWhiteSpace(entry.Source.ContentType)
                        ? entry.Source.ContentType
                        : entry.SourceFile.ContentType;

                    copiedKeys[index] = await productStorage.CopyFromCompanyDocumentAsync(
                        entry.SourceFile.FilePath,
                        fileName,
                        contentType,
                        cancellationToken);
                }
                finally
                {
                    semaphore.Release();
                }
            }).ToArray();

            await Task.WhenAll(copyTasks);

            if (copiedKeys.Any(string.IsNullOrWhiteSpace))
            {
                await CleanupBlobsAsync(copiedKeys);
                return AppResponse<List<ProductDocumentResponse>>.Fail(
                    MessageConstants.ProjectDossier.FileContentNotFound,
                    statusCode: HttpStatusCode.NotFound);
            }

            var response = await uow.ExecuteInTransactionAsync(async ct =>
            {
                var product = await products.GetForUpdateAsync(request.ProductId, includeIndustries: false, ct);
                if (product == null)
                {
                    return AppResponse<List<ProductDocumentResponse>>.Fail(
                        MessageConstants.Product.NotFound,
                        statusCode: HttpStatusCode.NotFound);
                }

                var newFiles = new List<FileAttachment>(validatedItems.Count);
                var newDocuments = new List<ProductDocument>(validatedItems.Count);

                for (var i = 0; i < validatedItems.Count; i++)
                {
                    var (item, sourceDoc, sourceFile) = validatedItems[i];
                    var fileName = !string.IsNullOrWhiteSpace(sourceDoc.FileName)
                        ? sourceDoc.FileName
                        : sourceFile.FileName;
                    var contentType = !string.IsNullOrWhiteSpace(sourceDoc.ContentType)
                        ? sourceDoc.ContentType
                        : sourceFile.ContentType;
                    var size = sourceDoc.FileSize > 0 ? sourceDoc.FileSize : sourceFile.Size;

                    var fileAttachment = new FileAttachment
                    {
                        AccessScope = FileAccessScope.PRODUCT_PRIVATE,
                        OwnerProductId = product.Id,
                        OwnerProjectId = null,
                        FileName = Path.GetFileName(fileName),
                        FilePath = copiedKeys[i]!,
                        StorageType = StorageTypeEnum.ProductPrivate,
                        ContentType = contentType,
                        Size = size
                    };
                    newFiles.Add(fileAttachment);

                    var rawDisplayName = !string.IsNullOrWhiteSpace(item.DisplayName)
                        ? item.DisplayName.Trim()
                        : (!string.IsNullOrWhiteSpace(sourceDoc.Title)
                            ? sourceDoc.Title.Trim()
                            : Path.GetFileNameWithoutExtension(fileName));

                    if (rawDisplayName.Length > 255)
                        rawDisplayName = rawDisplayName[..255];

                    var rawNotes = !string.IsNullOrWhiteSpace(item.Notes)
                        ? item.Notes.Trim()
                        : null;

                    var productDocument = new ProductDocument
                    {
                        ProductId = product.Id,
                        File = fileAttachment,
                        Type = request.Type,
                        DisplayName = rawDisplayName,
                        DocumentDate = item.DocumentDate ?? request.DocumentDate,
                        Notes = rawNotes,
                        AllowAiRead = item.AllowAiRead ?? request.AllowAiRead
                    };
                    newDocuments.Add(productDocument);
                }

                fileAttachments.AddRange(newFiles);
                productDocuments.AddRange(newDocuments);
                await productDocuments.SaveChangesAsync(ct);

                var result = newDocuments.Select(ProductDocumentMapper.ToResponse).ToList();
                return AppResponse<List<ProductDocumentResponse>>.Success(result, statusCode: HttpStatusCode.Created);
            }, cancellationToken: cancellationToken);

            if (!response.Result)
                await CleanupBlobsAsync(copiedKeys);

            return response;
        }
        catch
        {
            await CleanupBlobsAsync(copiedKeys);
            throw;
        }
    }

    private async Task CleanupBlobsAsync(IEnumerable<string?> keys)
    {
        foreach (var key in keys)
        {
            if (string.IsNullOrWhiteSpace(key))
                continue;

            try
            {
                await productStorage.DeleteBlobAsync(key, CancellationToken.None);
            }
            catch (Exception ex)
            {
                logger.LogWarning(ex, "Failed to clean up copied product document blob {StorageKey}", key);
            }
        }
    }
}
