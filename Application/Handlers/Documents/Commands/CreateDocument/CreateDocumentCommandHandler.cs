using System.Net;
using System.Text;
using Application.Common.Constants;
using Application.Common.Models;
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

namespace Application.Handlers.Documents.Commands.CreateDocument;

public class CreateDocumentCommandHandler(
    ICompanyDocumentRepository documentRepository,
    IDocumentFolderRepository folderRepository,
    IFileAttachmentRepository fileAttachmentRepository,
    ICurrentUserService currentUserService,
    IFileService fileService,
    IUnitOfWork unitOfWork)
    : IRequestHandler<CreateDocumentCommand, AppResponse<DocumentResponse>>
{
    public async Task<AppResponse<DocumentResponse>> Handle(
        CreateDocumentCommand request,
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
        var folder = allFolders.FirstOrDefault(f => f.Id == request.FolderId);
        if (folder == null)
        {
            return AppResponse<DocumentResponse>.Fail(
                MessageConstants.Document.FolderNotFound,
                statusCode: HttpStatusCode.NotFound);
        }

        var effectiveLevels = DocumentAccessHelper.ComputeEffectiveLevels(allFolders);
        var folderEffectiveLevel = effectiveLevels.GetValueOrDefault(folder.Id, folder.AccessLevel);
        if (!userMaxLevel.CanAccess(folderEffectiveLevel))
        {
            return AppResponse<DocumentResponse>.Fail(
                MessageConstants.Document.FolderAccessDenied,
                statusCode: HttpStatusCode.Forbidden);
        }

        if (!folder.IsActive)
        {
            return AppResponse<DocumentResponse>.Fail(
                MessageConstants.Document.FolderInactive,
                statusCode: HttpStatusCode.BadRequest);
        }

        var folderLanguage = DocumentAccessHelper.ComputeEffectiveLanguages(allFolders)[folder.Id];
        FileAttachment? uploadedFile = null;
        FileAttachment? replacedFile = null;
        try
        {
            var safeFileName = Path.GetFileName(request.File.FileName).Normalize(NormalizationForm.FormC).Trim();
            var contentType = DocumentFileValidation.GetContentType(safeFileName) ?? "application/octet-stream";
            var fileType = DocumentFileValidation.GetFileType(safeFileName);

            // Upload file outside the DB transaction to avoid holding locks/connections during I/O.
            await using (var stream = request.File.OpenReadStream())
            {
                uploadedFile = await fileService.UploadFileAsync(
                    stream,
                    safeFileName,
                    contentType,
                    StorageTypeEnum.DocumentPrivate,
                    cancellationToken: cancellationToken);
            }
            uploadedFile.AccessScope = FileAccessScope.DOCUMENT_PRIVATE;
            uploadedFile.OwnerProjectId = null;

            var result = await unitOfWork.ExecuteInTransactionAsync(async ct =>
            {
                var existingDocument = await documentRepository.FindManualByFolderAndFileNameForUpdateAsync(
                    folder.Id,
                    safeFileName,
                    ct);

                if (existingDocument != null)
                {
                    var existingRequiredLevel = (int)folderEffectiveLevel > (int)existingDocument.AccessLevel
                        ? folderEffectiveLevel
                        : existingDocument.AccessLevel;

                    if (!userMaxLevel.CanAccess(existingRequiredLevel))
                    {
                        return AppResponse<DocumentResponse>.Fail(
                            MessageConstants.Document.AccessDenied,
                            statusCode: HttpStatusCode.Forbidden);
                    }

                    fileAttachmentRepository.Add(uploadedFile);
                    await fileAttachmentRepository.SaveChangesAsync(ct);

                    replacedFile = existingDocument.FileAttachment;
                    existingDocument.FileAttachmentId = uploadedFile.Id;
                    existingDocument.FileAttachment = uploadedFile;
                    existingDocument.Title = request.Title;
                    if (!string.IsNullOrWhiteSpace(request.Summary))
                        existingDocument.Summary = request.Summary;
                    existingDocument.FileName = safeFileName;
                    existingDocument.FileType = fileType;
                    existingDocument.ContentType = contentType;
                    existingDocument.FileSize = uploadedFile.Size > 0 ? uploadedFile.Size : request.File.Length;
                    existingDocument.AccessLevel = request.AccessLevel;
                    if (request.AllowAiRead.HasValue)
                        existingDocument.AllowAiRead = request.AllowAiRead.Value;
                    // Re-uploading with the default choice must not clear a tag set earlier.
                    if (request.Language is not (null or DocumentLanguage.NONE))
                        existingDocument.Language = request.Language.Value;
                    existingDocument.SortOrder = request.SortOrder;
                    existingDocument.IsActive = request.IsActive;
                    existingDocument.AiIndexedVersion = null;
                    existingDocument.AiIndexJobId = null;

                    await documentRepository.SaveChangesAsync(ct);

                    return AppResponse<DocumentResponse>.Success(
                        DocumentResponse.FromEntity(existingDocument, folderEffectiveLevel, folderLanguage, folder),
                        MessageConstants.MessageResponse.Success,
                        HttpStatusCode.OK);
                }

                fileAttachmentRepository.Add(uploadedFile);
                await fileAttachmentRepository.SaveChangesAsync(ct);

                var document = new CompanyDocument
                {
                    FolderId = folder.Id,
                    Title = request.Title,
                    Summary = request.Summary,
                    Source = DocumentSource.MANUAL,
                    FileAttachmentId = uploadedFile.Id,
                    FileName = safeFileName,
                    FileType = fileType,
                    ContentType = contentType,
                    FileSize = uploadedFile.Size > 0 ? uploadedFile.Size : request.File.Length,
                    AccessLevel = request.AccessLevel,
                    AllowAiRead = request.AllowAiRead ?? true,
                    Language = request.Language ?? DocumentLanguage.NONE,
                    SortOrder = request.SortOrder,
                    IsActive = request.IsActive,
                    FileAttachment = uploadedFile
                };

                documentRepository.Add(document);
                await documentRepository.SaveChangesAsync(ct);

                return AppResponse<DocumentResponse>.Success(
                    DocumentResponse.FromEntity(document, folderEffectiveLevel, folderLanguage, folder),
                    MessageConstants.MessageResponse.Success,
                    HttpStatusCode.Created);
            }, cancellationToken: cancellationToken);

            if (result.Result && replacedFile != null)
            {
                try { await fileService.DeleteFileAsync(replacedFile, CancellationToken.None); }
                catch { /* Keep committed document overwrite even if old file cleanup fails */ }
            }
            else if (!result.Result && uploadedFile != null)
            {
                try { await fileService.DeleteFileAsync(uploadedFile, CancellationToken.None); }
                catch { /* Best-effort cleanup */ }
            }

            return result;
        }
        catch
        {
            if (uploadedFile != null)
            {
                try { await fileService.DeleteFileAsync(uploadedFile, CancellationToken.None); }
                catch { /* Preserve original exception if storage cleanup also fails */ }
            }
            throw;
        }
    }
}
