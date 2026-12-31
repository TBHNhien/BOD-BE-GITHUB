using System.Net;
using System.Text;
using Application.Common.Constants;
using Application.Common.Models;
using Application.Handlers.Documents.Commands.InitDocumentUpload;
using Application.Handlers.Documents.DTOs;
using Application.Handlers.Documents.Helpers;
using Application.Interfaces.Persistence;
using Application.Interfaces.Repositories.Business;
using Application.Interfaces.Repositories.System;
using Application.Interfaces.Services;
using Domain.Entities.Business;
using Domain.Entities.System;
using Domain.Enums;
using MediatR;

namespace Application.Handlers.Documents.Commands.CommitDocumentUpload;

public class CommitDocumentUploadCommandHandler(
    ICompanyDocumentRepository documentRepository,
    IDocumentFolderRepository folderRepository,
    IFileAttachmentRepository fileAttachmentRepository,
    ICurrentUserService currentUserService,
    IDocumentDirectUploadService directUploadService,
    IFileService fileService,
    IMemoryCachingService memoryCachingService,
    IUnitOfWork unitOfWork)
    : IRequestHandler<CommitDocumentUploadCommand, AppResponse<DocumentResponse>>
{
    public async Task<AppResponse<DocumentResponse>> Handle(
        CommitDocumentUploadCommand request,
        CancellationToken cancellationToken)
    {
        var userMaxLevel = DocumentAccessHelper.GetUserMaxLevel(currentUserService);
        if (!userMaxLevel.CanAccess(request.AccessLevel))
        {
            return AppResponse<DocumentResponse>.Fail(
                MessageConstants.Document.AccessLevelExceedsUser,
                statusCode: HttpStatusCode.Forbidden);
        }

        var ticketKey = InitDocumentUploadCommandHandler.TicketCachePrefix + request.StorageKey;
        var ticket = memoryCachingService.GetData<DirectUploadTicket>(ticketKey);
        if (ticket != null)
        {
            if (ticket.UserId != currentUserService.UserId || ticket.DocumentId != request.DocumentId)
            {
                return AppResponse<DocumentResponse>.Fail(
                    "Phiên tải tệp không hợp lệ hoặc không thuộc quyền thao tác của bạn.",
                    statusCode: HttpStatusCode.Forbidden);
            }
        }

        var allFolders = await folderRepository.GetAllOrderedAsync(cancellationToken);
        var effectiveLevels = DocumentAccessHelper.ComputeEffectiveLevels(allFolders);

        var targetFolder = allFolders.FirstOrDefault(f => f.Id == request.FolderId);
        if (targetFolder == null)
        {
            return AppResponse<DocumentResponse>.Fail(
                MessageConstants.Document.FolderNotFound,
                statusCode: HttpStatusCode.NotFound);
        }

        var targetFolderEffectiveLevel = effectiveLevels.GetValueOrDefault(targetFolder.Id, targetFolder.AccessLevel);
        if (!userMaxLevel.CanAccess(targetFolderEffectiveLevel))
        {
            return AppResponse<DocumentResponse>.Fail(
                MessageConstants.Document.FolderAccessDenied,
                statusCode: HttpStatusCode.Forbidden);
        }

        if (!targetFolder.IsActive)
        {
            return AppResponse<DocumentResponse>.Fail(
                MessageConstants.Document.FolderInactive,
                statusCode: HttpStatusCode.BadRequest);
        }

        if (await fileAttachmentRepository.AnyAsync(
            predicate: x => x.FilePath == request.StorageKey,
            cancellationToken: cancellationToken))
        {
            return AppResponse<DocumentResponse>.Fail(
                "Tệp tải lên này đã được gắn cho tài liệu khác.",
                statusCode: HttpStatusCode.Conflict);
        }

        var uploadedBlob = await directUploadService.VerifyUploadedBlobAsync(request.StorageKey, cancellationToken);
        if (uploadedBlob == null)
        {
            return AppResponse<DocumentResponse>.Fail(
                "Không tìm thấy tệp đã tải lên trên kho lưu trữ. Vui lòng thử tải lại.",
                statusCode: HttpStatusCode.BadRequest);
        }

        var safeFileName = Path.GetFileName(request.FileName).Normalize(NormalizationForm.FormC).Trim();
        if (!DocumentFileValidation.HasValidDirectUploadSize(uploadedBlob.Size))
        {
            await TryDeleteBlobAsync(request.StorageKey);
            return AppResponse<DocumentResponse>.Fail(
                "Dung lượng tệp phải lớn hơn 0 và không vượt quá 1.5 GB.",
                statusCode: HttpStatusCode.BadRequest);
        }

        if (!DocumentFileValidation.HasValidHeaderBytes(safeFileName, uploadedBlob.HeaderBytes))
        {
            await TryDeleteBlobAsync(request.StorageKey);
            return AppResponse<DocumentResponse>.Fail(
                MessageConstants.Document.FileInvalidContent,
                statusCode: HttpStatusCode.BadRequest);
        }

        var contentType = DocumentFileValidation.GetContentType(safeFileName) ?? "application/octet-stream";
        var fileType = DocumentFileValidation.GetFileType(safeFileName);

        var newAttachment = new FileAttachment
        {
            AccessScope = FileAccessScope.DOCUMENT_PRIVATE,
            OwnerProjectId = null,
            FileName = safeFileName,
            FilePath = request.StorageKey,
            StorageType = StorageTypeEnum.DocumentPrivate,
            ContentType = contentType,
            Size = uploadedBlob.Size
        };

        var folderLanguage = DocumentAccessHelper.ComputeEffectiveLanguages(allFolders)[targetFolder.Id];
        FileAttachment? replacedFile = null;

        try
        {
            var result = await unitOfWork.ExecuteInTransactionAsync(async ct =>
            {
                if (!request.DocumentId.HasValue)
                {
                    var duplicateDocument = await documentRepository.FindManualByFolderAndFileNameForUpdateAsync(
                        targetFolder.Id,
                        safeFileName,
                        ct);

                    if (duplicateDocument != null)
                    {
                        var duplicateRequiredLevel = (int)targetFolderEffectiveLevel > (int)duplicateDocument.AccessLevel
                            ? targetFolderEffectiveLevel
                            : duplicateDocument.AccessLevel;

                        if (!userMaxLevel.CanAccess(duplicateRequiredLevel))
                        {
                            return AppResponse<DocumentResponse>.Fail(
                                MessageConstants.Document.AccessDenied,
                                statusCode: HttpStatusCode.Forbidden);
                        }

                        fileAttachmentRepository.Add(newAttachment);
                        await fileAttachmentRepository.SaveChangesAsync(ct);

                        replacedFile = duplicateDocument.FileAttachment;
                        duplicateDocument.FileAttachmentId = newAttachment.Id;
                        duplicateDocument.FileAttachment = newAttachment;
                        duplicateDocument.Title = request.Title;
                        if (!string.IsNullOrWhiteSpace(request.Summary))
                            duplicateDocument.Summary = request.Summary;
                        duplicateDocument.FileName = safeFileName;
                        duplicateDocument.FileType = fileType;
                        duplicateDocument.ContentType = contentType;
                        duplicateDocument.FileSize = uploadedBlob.Size;
                        duplicateDocument.AccessLevel = request.AccessLevel;
                        if (request.AllowAiRead.HasValue)
                            duplicateDocument.AllowAiRead = request.AllowAiRead.Value;
                        // Re-uploading with the default choice must not clear a tag set earlier.
                        if (request.Language is not (null or DocumentLanguage.NONE))
                            duplicateDocument.Language = request.Language.Value;
                        duplicateDocument.SortOrder = request.SortOrder;
                        duplicateDocument.IsActive = request.IsActive;
                        duplicateDocument.AiIndexedVersion = null;
                        duplicateDocument.AiIndexJobId = null;

                        await documentRepository.SaveChangesAsync(ct);

                        return AppResponse<DocumentResponse>.Success(
                            DocumentResponse.FromEntity(duplicateDocument, targetFolderEffectiveLevel, folderLanguage, targetFolder),
                            MessageConstants.MessageResponse.Success,
                            HttpStatusCode.OK);
                    }

                    fileAttachmentRepository.Add(newAttachment);
                    await fileAttachmentRepository.SaveChangesAsync(ct);

                    var document = new CompanyDocument
                    {
                        FolderId = targetFolder.Id,
                        Title = request.Title,
                        Summary = request.Summary,
                        Source = DocumentSource.MANUAL,
                        FileAttachmentId = newAttachment.Id,
                        FileName = safeFileName,
                        FileType = fileType,
                        ContentType = contentType,
                        FileSize = uploadedBlob.Size,
                        AccessLevel = request.AccessLevel,
                        AllowAiRead = request.AllowAiRead ?? true,
                        Language = request.Language ?? DocumentLanguage.NONE,
                        SortOrder = request.SortOrder,
                        IsActive = request.IsActive,
                        FileAttachment = newAttachment
                    };

                    documentRepository.Add(document);
                    await documentRepository.SaveChangesAsync(ct);

                    return AppResponse<DocumentResponse>.Success(
                        DocumentResponse.FromEntity(document, targetFolderEffectiveLevel, folderLanguage, targetFolder),
                        MessageConstants.MessageResponse.Success,
                        HttpStatusCode.Created);
                }

                var existingDocument = await documentRepository.GetForUpdateWithFileAsync(request.DocumentId.Value, ct);
                if (existingDocument == null)
                {
                    return AppResponse<DocumentResponse>.Fail(
                        MessageConstants.Document.NotFound,
                        statusCode: HttpStatusCode.NotFound);
                }

                var currentFolderLevel = effectiveLevels.GetValueOrDefault(existingDocument.FolderId, DocumentAccessLevel.ALL);
                var currentRequiredLevel = (int)currentFolderLevel > (int)existingDocument.AccessLevel
                    ? currentFolderLevel
                    : existingDocument.AccessLevel;

                if (!userMaxLevel.CanAccess(currentRequiredLevel))
                {
                    return AppResponse<DocumentResponse>.Fail(
                        MessageConstants.Document.AccessDenied,
                        statusCode: HttpStatusCode.Forbidden);
                }

                if (existingDocument.Source == DocumentSource.SHAREPOINT)
                {
                    return AppResponse<DocumentResponse>.Fail(
                        MessageConstants.Document.SharePointFileReplaceNotAllowed,
                        statusCode: HttpStatusCode.BadRequest);
                }

                fileAttachmentRepository.Add(newAttachment);
                await fileAttachmentRepository.SaveChangesAsync(ct);

                replacedFile = existingDocument.FileAttachment;
                existingDocument.FileAttachmentId = newAttachment.Id;
                existingDocument.FileAttachment = newAttachment;
                existingDocument.FolderId = targetFolder.Id;
                existingDocument.Title = request.Title;
                existingDocument.Summary = request.Summary;
                existingDocument.FileName = safeFileName;
                existingDocument.FileType = fileType;
                existingDocument.ContentType = contentType;
                existingDocument.FileSize = uploadedBlob.Size;
                existingDocument.AccessLevel = request.AccessLevel;
                if (request.AllowAiRead.HasValue)
                    existingDocument.AllowAiRead = request.AllowAiRead.Value;
                if (request.Language.HasValue)
                    existingDocument.Language = request.Language.Value;
                existingDocument.SortOrder = request.SortOrder;
                existingDocument.IsActive = request.IsActive;

                await documentRepository.SaveChangesAsync(ct);

                return AppResponse<DocumentResponse>.Success(
                    DocumentResponse.FromEntity(existingDocument, targetFolderEffectiveLevel, folderLanguage, targetFolder),
                    MessageConstants.MessageResponse.Success);
            }, cancellationToken: cancellationToken);

            memoryCachingService.ClearData(ticketKey);

            if (result.Result && replacedFile != null)
            {
                try { await fileService.DeleteFileAsync(replacedFile, CancellationToken.None); }
                catch { /* Keep committed document update even if old file cleanup fails */ }
            }
            else if (!result.Result)
            {
                await TryDeleteBlobAsync(request.StorageKey);
            }

            return result;
        }
        catch
        {
            await TryDeleteBlobAsync(request.StorageKey);
            throw;
        }
    }

    private async Task TryDeleteBlobAsync(string storageKey)
    {
        try { await directUploadService.DeleteBlobAsync(storageKey, CancellationToken.None); }
        catch { /* Best-effort cleanup */ }
    }
}
