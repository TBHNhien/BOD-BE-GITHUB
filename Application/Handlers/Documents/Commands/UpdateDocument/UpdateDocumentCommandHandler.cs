using System.Net;
using Application.Common.Constants;
using Application.Common.Models;
using Application.Handlers.Documents.DTOs;
using Application.Handlers.Documents.Helpers;
using Application.Interfaces.Persistence;
using Application.Interfaces.Repositories.Business;
using Application.Interfaces.Repositories.System;
using Application.Interfaces.Services;
using Domain.Entities.System;
using Domain.Enums;
using MediatR;

namespace Application.Handlers.Documents.Commands.UpdateDocument;

public class UpdateDocumentCommandHandler(
    ICompanyDocumentRepository documentRepository,
    IDocumentFolderRepository folderRepository,
    IFileAttachmentRepository fileAttachmentRepository,
    ICurrentUserService currentUserService,
    IFileService fileService,
    IUnitOfWork unitOfWork)
    : IRequestHandler<UpdateDocumentCommand, AppResponse<DocumentResponse>>
{
    public async Task<AppResponse<DocumentResponse>> Handle(
        UpdateDocumentCommand request,
        CancellationToken cancellationToken)
    {
        var userMaxLevel = DocumentAccessHelper.GetUserMaxLevel(currentUserService);
        if (!userMaxLevel.CanAccess(request.AccessLevel))
        {
            return AppResponse<DocumentResponse>.Fail(
                MessageConstants.Document.AccessLevelExceedsUser,
                statusCode: HttpStatusCode.Forbidden);
        }

        var allFolders = await folderRepository.GetAllOrderedAsync(cancellationToken);
        var effectiveLevels = DocumentAccessHelper.ComputeEffectiveLevels(allFolders);
        var effectiveLanguages = DocumentAccessHelper.ComputeEffectiveLanguages(allFolders);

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

        string? safeFileName = null;
        string? contentType = null;
        string? fileType = null;

        if (request.File != null)
        {
            // Pre-check outside transaction so we never upload files for invalid or unauthorized requests.
            var existingDocument = await documentRepository.FirstOrDefaultAsync(
                predicate: x => x.Id == request.Id,
                asNoTracking: true,
                cancellationToken: cancellationToken);
            if (existingDocument == null)
            {
                return AppResponse<DocumentResponse>.Fail(
                    MessageConstants.Document.NotFound,
                    statusCode: HttpStatusCode.NotFound);
            }

            var existingFolderLevel = effectiveLevels.GetValueOrDefault(existingDocument.FolderId, DocumentAccessLevel.ALL);
            var existingRequiredLevel = (int)existingFolderLevel > (int)existingDocument.AccessLevel
                ? existingFolderLevel
                : existingDocument.AccessLevel;

            if (!userMaxLevel.CanAccess(existingRequiredLevel))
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

            safeFileName = Path.GetFileName(request.File.FileName);
            contentType = DocumentFileValidation.GetContentType(safeFileName) ?? "application/octet-stream";
            fileType = DocumentFileValidation.GetFileType(safeFileName);
        }

        FileAttachment? newUploadedFile = null;
        FileAttachment? replacedFile = null;

        try
        {
            if (request.File != null)
            {
                // Upload file outside the DB transaction to avoid holding locks/connections during I/O.
                await using var stream = request.File.OpenReadStream();
                newUploadedFile = await fileService.UploadFileAsync(
                    stream,
                    safeFileName!,
                    contentType!,
                    StorageTypeEnum.DocumentPrivate,
                    cancellationToken: cancellationToken);
                newUploadedFile.AccessScope = FileAccessScope.DOCUMENT_PRIVATE;
                newUploadedFile.OwnerProjectId = null;
            }

            var result = await unitOfWork.ExecuteInTransactionAsync(async ct =>
            {
                var document = await documentRepository.GetForUpdateWithFileAsync(request.Id, ct);
                if (document == null)
                {
                    return AppResponse<DocumentResponse>.Fail(
                        MessageConstants.Document.NotFound,
                        statusCode: HttpStatusCode.NotFound);
                }

                var currentFolderLevel = effectiveLevels.GetValueOrDefault(document.FolderId, DocumentAccessLevel.ALL);
                var currentRequiredLevel = (int)currentFolderLevel > (int)document.AccessLevel
                    ? currentFolderLevel
                    : document.AccessLevel;

                if (!userMaxLevel.CanAccess(currentRequiredLevel))
                {
                    return AppResponse<DocumentResponse>.Fail(
                        MessageConstants.Document.AccessDenied,
                        statusCode: HttpStatusCode.Forbidden);
                }

                if (newUploadedFile != null)
                {
                    if (document.Source == DocumentSource.SHAREPOINT)
                    {
                        return AppResponse<DocumentResponse>.Fail(
                            MessageConstants.Document.SharePointFileReplaceNotAllowed,
                            statusCode: HttpStatusCode.BadRequest);
                    }

                    fileAttachmentRepository.Add(newUploadedFile);
                    await fileAttachmentRepository.SaveChangesAsync(ct);

                    replacedFile = document.FileAttachment;
                    document.FileAttachmentId = newUploadedFile.Id;
                    document.FileAttachment = newUploadedFile;
                    document.FileName = safeFileName!;
                    document.FileType = fileType!;
                    document.ContentType = contentType!;
                    document.FileSize = newUploadedFile.Size > 0 ? newUploadedFile.Size : request.File!.Length;
                }

                // For SharePoint documents, keep folder owned by SharePoint sync; for manual documents allow moving folders.
                if (document.Source == DocumentSource.MANUAL)
                {
                    document.FolderId = targetFolder.Id;
                }

                document.Title = request.Title;
                document.Summary = request.Summary;
                document.AccessLevel = request.AccessLevel;
                if (request.AllowAiRead.HasValue)
                    document.AllowAiRead = request.AllowAiRead.Value;
                if (request.Language.HasValue)
                    document.Language = request.Language.Value;
                document.SortOrder = request.SortOrder;
                document.IsActive = request.IsActive;

                // Entity is already tracked by GetForUpdateWithFileAsync; save changes directly without re-attaching navigation graphs.
                await documentRepository.SaveChangesAsync(ct);

                var responseFolder = document.Source == DocumentSource.MANUAL ? targetFolder : document.Folder;
                var responseFolderLevel = effectiveLevels.GetValueOrDefault(document.FolderId, targetFolderEffectiveLevel);
                return AppResponse<DocumentResponse>.Success(
                    DocumentResponse.FromEntity(
                        document,
                        responseFolderLevel,
                        effectiveLanguages.GetValueOrDefault(document.FolderId),
                        responseFolder),
                    MessageConstants.MessageResponse.Success);
            }, cancellationToken: cancellationToken);

            if (result.Result && replacedFile != null)
            {
                try
                {
                    await fileService.DeleteFileAsync(replacedFile, CancellationToken.None);
                }
                catch
                {
                    // Keep the committed document update even if old file cleanup fails.
                }
            }
            else if (!result.Result && newUploadedFile != null)
            {
                try
                {
                    await fileService.DeleteFileAsync(newUploadedFile, CancellationToken.None);
                }
                catch
                {
                    // Ignore cleanup failure after unsuccessful DB result.
                }
            }

            return result;
        }
        catch
        {
            if (newUploadedFile != null)
            {
                try { await fileService.DeleteFileAsync(newUploadedFile, CancellationToken.None); }
                catch { /* Preserve original exception if storage cleanup also fails */ }
            }
            throw;
        }
    }
}
