using System.Net;
using Application.Common.Constants;
using Application.Common.Models;
using Application.Handlers.Documents.DTOs;
using Application.Handlers.Documents.Helpers;
using Application.Interfaces.Repositories.Business;
using Application.Interfaces.Services;
using Domain.Enums;
using MediatR;

namespace Application.Handlers.Documents.Commands.InitDocumentUpload;

public class InitDocumentUploadCommandHandler(
    ICompanyDocumentRepository documentRepository,
    IDocumentFolderRepository folderRepository,
    ICurrentUserService currentUserService,
    IDocumentDirectUploadService directUploadService,
    IMemoryCachingService memoryCachingService)
    : IRequestHandler<InitDocumentUploadCommand, AppResponse<InitDocumentUploadResponse>>
{
    public const string TicketCachePrefix = "DocDirectUpload:";

    public async Task<AppResponse<InitDocumentUploadResponse>> Handle(
        InitDocumentUploadCommand request,
        CancellationToken cancellationToken)
    {
        if (!directUploadService.IsDirectUploadSupported)
        {
            return AppResponse<InitDocumentUploadResponse>.Fail(
                "Kho lưu trữ Azure Blob Storage chưa được cấu hình để tải tệp trực tiếp.",
                statusCode: HttpStatusCode.ServiceUnavailable);
        }

        var userMaxLevel = DocumentAccessHelper.GetUserMaxLevel(currentUserService);
        if (!userMaxLevel.CanAccess(request.AccessLevel))
        {
            return AppResponse<InitDocumentUploadResponse>.Fail(
                MessageConstants.Document.AccessLevelExceedsUser,
                statusCode: HttpStatusCode.Forbidden);
        }

        var allFolders = await folderRepository.GetAllOrderedAsync(cancellationToken);
        var effectiveLevels = DocumentAccessHelper.ComputeEffectiveLevels(allFolders);

        var folder = allFolders.FirstOrDefault(f => f.Id == request.FolderId);
        if (folder == null)
        {
            return AppResponse<InitDocumentUploadResponse>.Fail(
                MessageConstants.Document.FolderNotFound,
                statusCode: HttpStatusCode.NotFound);
        }

        var folderEffectiveLevel = effectiveLevels.GetValueOrDefault(folder.Id, folder.AccessLevel);
        if (!userMaxLevel.CanAccess(folderEffectiveLevel))
        {
            return AppResponse<InitDocumentUploadResponse>.Fail(
                MessageConstants.Document.FolderAccessDenied,
                statusCode: HttpStatusCode.Forbidden);
        }

        if (!folder.IsActive)
        {
            return AppResponse<InitDocumentUploadResponse>.Fail(
                MessageConstants.Document.FolderInactive,
                statusCode: HttpStatusCode.BadRequest);
        }

        if (request.DocumentId.HasValue)
        {
            var existingDocument = await documentRepository.FirstOrDefaultAsync(
                predicate: x => x.Id == request.DocumentId.Value,
                asNoTracking: true,
                cancellationToken: cancellationToken);

            if (existingDocument == null)
            {
                return AppResponse<InitDocumentUploadResponse>.Fail(
                    MessageConstants.Document.NotFound,
                    statusCode: HttpStatusCode.NotFound);
            }

            var existingFolderLevel = effectiveLevels.GetValueOrDefault(existingDocument.FolderId, DocumentAccessLevel.ALL);
            var existingRequiredLevel = (int)existingFolderLevel > (int)existingDocument.AccessLevel
                ? existingFolderLevel
                : existingDocument.AccessLevel;

            if (!userMaxLevel.CanAccess(existingRequiredLevel))
            {
                return AppResponse<InitDocumentUploadResponse>.Fail(
                    MessageConstants.Document.AccessDenied,
                    statusCode: HttpStatusCode.Forbidden);
            }

            if (existingDocument.Source == DocumentSource.SHAREPOINT)
            {
                return AppResponse<InitDocumentUploadResponse>.Fail(
                    MessageConstants.Document.SharePointFileReplaceNotAllowed,
                    statusCode: HttpStatusCode.BadRequest);
            }
        }

        var safeFileName = Path.GetFileName(request.FileName);
        var contentType = DocumentFileValidation.GetContentType(safeFileName) ?? "application/octet-stream";

        var sasInfo = await directUploadService.CreateUploadSasAsync(
            safeFileName,
            contentType,
            request.FileSize,
            cancellationToken);

        memoryCachingService.SetData(
            TicketCachePrefix + sasInfo.StorageKey,
            new DirectUploadTicket(
                UserId: currentUserService.UserId,
                DocumentId: request.DocumentId));

        return AppResponse<InitDocumentUploadResponse>.Success(
            new InitDocumentUploadResponse
            {
                StorageKey = sasInfo.StorageKey,
                UploadUrl = sasInfo.UploadUrl,
                ExpiresAtUtc = sasInfo.ExpiresAtUtc,
                RequiredHeaders = sasInfo.RequiredHeaders,
                MaxFileSizeBytes = DocumentFileValidation.MaxDirectUploadFileSizeBytes
            },
            MessageConstants.MessageResponse.Success);
    }
}

public sealed record DirectUploadTicket(ulong? UserId, ulong? DocumentId);
