using System.Net;
using Application.Common.Constants;
using Application.Common.Models;
using Application.Handlers.Documents.DTOs;
using Application.Handlers.Documents.Helpers;
using Application.Interfaces.Repositories.Business;
using Application.Interfaces.Services;
using Domain.Enums;
using MediatR;

namespace Application.Handlers.Documents.Queries.GetDocumentPreview;

public class GetDocumentPreviewQueryHandler(
    ICompanyDocumentRepository documentRepository,
    IDocumentFolderRepository folderRepository,
    ICurrentUserService currentUserService,
    ISharePointDocumentClient sharePointClient,
    IDocumentDirectUploadService directUploadService)
    : IRequestHandler<GetDocumentPreviewQuery, AppResponse<DocumentPreviewResponse>>
{
    private static bool SupportsDirectInlinePreview(string contentType)
    {
        var mime = contentType.Split(';')[0].Trim().ToLowerInvariant();
        return mime is "application/pdf"
            or "image/png"
            or "image/jpeg"
            or "image/webp"
            or "video/mp4"
            or "text/plain"
            or "text/markdown";
    }
    public async Task<AppResponse<DocumentPreviewResponse>> Handle(
        GetDocumentPreviewQuery request,
        CancellationToken cancellationToken)
    {
        var document = await documentRepository.GetWithDetailsAsync(request.Id, cancellationToken);
        if (document == null)
            return AppResponse<DocumentPreviewResponse>.Fail(MessageConstants.Document.NotFound, statusCode: HttpStatusCode.NotFound);

        if (document.Source == DocumentSource.SHAREPOINT && !await sharePointClient.IsUserEnabledAsync(cancellationToken))
            return AppResponse<DocumentPreviewResponse>.Fail(MessageConstants.Document.NotFound, statusCode: HttpStatusCode.NotFound);

        var userMaxLevel = DocumentAccessHelper.GetUserMaxLevel(currentUserService);
        var allFolders = await folderRepository.GetAllOrderedAsync(cancellationToken);
        var effectiveLevels = DocumentAccessHelper.ComputeEffectiveLevels(allFolders);
        var folderEffectiveLevel = effectiveLevels.GetValueOrDefault(document.FolderId, DocumentAccessLevel.ALL);
        var requiredLevel = (int)folderEffectiveLevel > (int)document.AccessLevel ? folderEffectiveLevel : document.AccessLevel;

        if (!userMaxLevel.CanAccess(requiredLevel))
            return AppResponse<DocumentPreviewResponse>.Fail(MessageConstants.Document.AccessDenied, statusCode: HttpStatusCode.Forbidden);

        var fileName = !string.IsNullOrWhiteSpace(document.FileName)
            ? document.FileName
            : (document.FileAttachment?.FileName ?? $"document-{document.Id}");
        var contentType = !string.IsNullOrWhiteSpace(document.ContentType)
            ? document.ContentType
            : (!string.IsNullOrWhiteSpace(document.FileAttachment?.ContentType)
                ? document.FileAttachment.ContentType
                : "application/octet-stream");
        var size = document.FileSize > 0 ? document.FileSize : (document.FileAttachment?.Size ?? 0);
        var fallbackFileUrl = $"/api/documents/{document.Id}/file";

        if (document.Source == DocumentSource.SHAREPOINT)
        {
            if (string.IsNullOrWhiteSpace(document.ExternalDriveId) || string.IsNullOrWhiteSpace(document.ExternalItemId))
                return AppResponse<DocumentPreviewResponse>.Fail(MessageConstants.Document.NotFound, statusCode: HttpStatusCode.NotFound);

            if (!await sharePointClient.IsConfiguredAsync(cancellationToken))
                return AppResponse<DocumentPreviewResponse>.Fail(MessageConstants.Document.SharePointNotConfigured, statusCode: HttpStatusCode.BadRequest);

            var preview = await sharePointClient.CreatePreviewLinkAsync(
                document.ExternalDriveId,
                document.ExternalItemId,
                cancellationToken);

            if (!string.IsNullOrWhiteSpace(preview?.GetUrl))
            {
                return AppResponse<DocumentPreviewResponse>.Success(new DocumentPreviewResponse
                {
                    Mode = "EMBED_URL",
                    PreviewUrl = preview.GetUrl,
                    FallbackFileUrl = fallbackFileUrl,
                    FileName = fileName,
                    ContentType = contentType,
                    Size = size
                });
            }

            return AppResponse<DocumentPreviewResponse>.Success(new DocumentPreviewResponse
            {
                Mode = "FILE_STREAM",
                PreviewUrl = null,
                FallbackFileUrl = fallbackFileUrl,
                FileName = fileName,
                ContentType = contentType,
                Size = size
            });
        }

        if (document.FileAttachment == null || document.FileAttachment.AccessScope != FileAccessScope.DOCUMENT_PRIVATE)
            return AppResponse<DocumentPreviewResponse>.Fail(MessageConstants.Document.NotFound, statusCode: HttpStatusCode.NotFound);

        if (SupportsDirectInlinePreview(contentType)
            && !string.IsNullOrWhiteSpace(document.FileAttachment.FilePath)
            && directUploadService.IsDirectUploadSupported)
        {
            var inlineSasUrl = await directUploadService.CreateReadDownloadSasUrlAsync(
                document.FileAttachment.FilePath,
                fileName,
                contentType,
                asAttachment: false,
                cancellationToken);

            if (!string.IsNullOrWhiteSpace(inlineSasUrl))
            {
                return AppResponse<DocumentPreviewResponse>.Success(new DocumentPreviewResponse
                {
                    Mode = "EMBED_URL",
                    PreviewUrl = inlineSasUrl,
                    FallbackFileUrl = fallbackFileUrl,
                    FileName = fileName,
                    ContentType = contentType,
                    Size = size
                });
            }
        }

        return AppResponse<DocumentPreviewResponse>.Success(new DocumentPreviewResponse
        {
            Mode = "FILE_STREAM",
            PreviewUrl = null,
            FallbackFileUrl = fallbackFileUrl,
            FileName = fileName,
            ContentType = contentType,
            Size = size
        });
    }
}
