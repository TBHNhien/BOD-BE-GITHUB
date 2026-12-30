using System.Net;
using Application.Common.Constants;
using Application.Common.Models;
using Application.Handlers.Documents.DTOs;
using Application.Handlers.Documents.Helpers;
using Application.Interfaces.Repositories.Business;
using Application.Interfaces.Services;
using Domain.Enums;
using MediatR;

namespace Application.Handlers.Documents.Queries.GetDocumentDownloadUrl;

public class GetDocumentDownloadUrlQueryHandler(
    ICompanyDocumentRepository documentRepository,
    IDocumentFolderRepository folderRepository,
    ICurrentUserService currentUserService,
    ISharePointDocumentClient sharePointClient,
    IDocumentDirectUploadService directUploadService)
    : IRequestHandler<GetDocumentDownloadUrlQuery, AppResponse<DocumentDownloadUrlResponse>>
{
    public async Task<AppResponse<DocumentDownloadUrlResponse>> Handle(
        GetDocumentDownloadUrlQuery request,
        CancellationToken cancellationToken)
    {
        var document = await documentRepository.GetWithDetailsAsync(request.Id, cancellationToken);
        if (document == null)
            return AppResponse<DocumentDownloadUrlResponse>.Fail(MessageConstants.Document.NotFound, statusCode: HttpStatusCode.NotFound);

        if (document.Source == DocumentSource.SHAREPOINT && !await sharePointClient.IsUserEnabledAsync(cancellationToken))
            return AppResponse<DocumentDownloadUrlResponse>.Fail(MessageConstants.Document.NotFound, statusCode: HttpStatusCode.NotFound);

        var userMaxLevel = DocumentAccessHelper.GetUserMaxLevel(currentUserService);
        var allFolders = await folderRepository.GetAllOrderedAsync(cancellationToken);
        var effectiveLevels = DocumentAccessHelper.ComputeEffectiveLevels(allFolders);
        var folderEffectiveLevel = effectiveLevels.GetValueOrDefault(document.FolderId, DocumentAccessLevel.ALL);
        var requiredLevel = (int)folderEffectiveLevel > (int)document.AccessLevel ? folderEffectiveLevel : document.AccessLevel;

        if (!userMaxLevel.CanAccess(requiredLevel))
            return AppResponse<DocumentDownloadUrlResponse>.Fail(MessageConstants.Document.AccessDenied, statusCode: HttpStatusCode.Forbidden);

        var fileName = !string.IsNullOrWhiteSpace(document.FileName)
            ? document.FileName
            : (document.FileAttachment?.FileName ?? $"document-{document.Id}");
        var contentType = !string.IsNullOrWhiteSpace(document.ContentType)
            ? document.ContentType
            : (!string.IsNullOrWhiteSpace(document.FileAttachment?.ContentType)
                ? document.FileAttachment.ContentType
                : "application/octet-stream");
        var size = document.FileSize > 0 ? document.FileSize : (document.FileAttachment?.Size ?? 0);
        var fallbackFileUrl = $"/api/documents/{document.Id}/file?download=true";

        if (document.Source == DocumentSource.SHAREPOINT)
        {
            if (string.IsNullOrWhiteSpace(document.ExternalDriveId) || string.IsNullOrWhiteSpace(document.ExternalItemId))
                return AppResponse<DocumentDownloadUrlResponse>.Fail(MessageConstants.Document.NotFound, statusCode: HttpStatusCode.NotFound);

            if (!await sharePointClient.IsConfiguredAsync(cancellationToken))
                return AppResponse<DocumentDownloadUrlResponse>.Fail(MessageConstants.Document.SharePointNotConfigured, statusCode: HttpStatusCode.BadRequest);

            var downloadUrl = await sharePointClient.GetDownloadUrlAsync(
                document.ExternalDriveId,
                document.ExternalItemId,
                cancellationToken);

            if (!string.IsNullOrWhiteSpace(downloadUrl))
            {
                return AppResponse<DocumentDownloadUrlResponse>.Success(new DocumentDownloadUrlResponse
                {
                    Mode = "DIRECT_URL",
                    DownloadUrl = downloadUrl,
                    FallbackFileUrl = fallbackFileUrl,
                    FileName = fileName,
                    ContentType = contentType,
                    Size = size
                });
            }

            return AppResponse<DocumentDownloadUrlResponse>.Success(new DocumentDownloadUrlResponse
            {
                Mode = "FILE_STREAM",
                DownloadUrl = null,
                FallbackFileUrl = fallbackFileUrl,
                FileName = fileName,
                ContentType = contentType,
                Size = size
            });
        }

        if (document.FileAttachment == null || document.FileAttachment.AccessScope != FileAccessScope.DOCUMENT_PRIVATE)
            return AppResponse<DocumentDownloadUrlResponse>.Fail(MessageConstants.Document.NotFound, statusCode: HttpStatusCode.NotFound);

        if (directUploadService.IsDirectUploadSupported)
        {
            var sasDownloadUrl = await directUploadService.CreateReadDownloadSasUrlAsync(
                document.FileAttachment.FilePath,
                fileName,
                contentType,
                asAttachment: true,
                cancellationToken);

            if (!string.IsNullOrWhiteSpace(sasDownloadUrl))
            {
                return AppResponse<DocumentDownloadUrlResponse>.Success(new DocumentDownloadUrlResponse
                {
                    Mode = "DIRECT_URL",
                    DownloadUrl = sasDownloadUrl,
                    FallbackFileUrl = fallbackFileUrl,
                    FileName = fileName,
                    ContentType = contentType,
                    Size = size
                });
            }
        }

        return AppResponse<DocumentDownloadUrlResponse>.Success(new DocumentDownloadUrlResponse
        {
            Mode = "FILE_STREAM",
            DownloadUrl = null,
            FallbackFileUrl = fallbackFileUrl,
            FileName = fileName,
            ContentType = contentType,
            Size = size
        });
    }
}
