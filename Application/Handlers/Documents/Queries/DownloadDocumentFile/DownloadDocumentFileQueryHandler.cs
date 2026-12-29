using System.Net;
using Application.Common.Constants;
using Application.Common.Models;
using Application.Handlers.Documents.DTOs;
using Application.Handlers.Documents.Helpers;
using Application.Interfaces.Repositories.Business;
using Application.Interfaces.Services;
using Domain.Enums;
using MediatR;

namespace Application.Handlers.Documents.Queries.DownloadDocumentFile;

public class DownloadDocumentFileQueryHandler(
    ICompanyDocumentRepository documentRepository,
    IDocumentFolderRepository folderRepository,
    ICurrentUserService currentUserService,
    IFileService fileService,
    ISharePointDocumentClient sharePointClient)
    : IRequestHandler<DownloadDocumentFileQuery, AppResponse<DocumentFileDownloadResult>>
{
    public async Task<AppResponse<DocumentFileDownloadResult>> Handle(
        DownloadDocumentFileQuery request,
        CancellationToken cancellationToken)
    {
        var document = await documentRepository.GetWithDetailsAsync(request.Id, cancellationToken);
        if (document == null)
            return AppResponse<DocumentFileDownloadResult>.Fail(MessageConstants.Document.NotFound, statusCode: HttpStatusCode.NotFound);

        if (document.Source == DocumentSource.SHAREPOINT && !await sharePointClient.IsUserEnabledAsync(cancellationToken))
            return AppResponse<DocumentFileDownloadResult>.Fail(MessageConstants.Document.NotFound, statusCode: HttpStatusCode.NotFound);

        var userMaxLevel = DocumentAccessHelper.GetUserMaxLevel(currentUserService);
        var allFolders = await folderRepository.GetAllOrderedAsync(cancellationToken);
        var effectiveLevels = DocumentAccessHelper.ComputeEffectiveLevels(allFolders);
        var folderEffectiveLevel = effectiveLevels.GetValueOrDefault(document.FolderId, DocumentAccessLevel.ALL);
        var requiredLevel = (int)folderEffectiveLevel > (int)document.AccessLevel ? folderEffectiveLevel : document.AccessLevel;

        if (!userMaxLevel.CanAccess(requiredLevel))
            return AppResponse<DocumentFileDownloadResult>.Fail(MessageConstants.Document.AccessDenied, statusCode: HttpStatusCode.Forbidden);

        Stream stream;
        if (document.Source == DocumentSource.SHAREPOINT)
        {
            if (string.IsNullOrWhiteSpace(document.ExternalDriveId) || string.IsNullOrWhiteSpace(document.ExternalItemId))
                return AppResponse<DocumentFileDownloadResult>.Fail(MessageConstants.Document.NotFound, statusCode: HttpStatusCode.NotFound);

            if (!sharePointClient.IsConfigured())
                return AppResponse<DocumentFileDownloadResult>.Fail(MessageConstants.Document.SharePointNotConfigured, statusCode: HttpStatusCode.BadRequest);

            stream = await sharePointClient.OpenFileStreamAsync(document.ExternalDriveId, document.ExternalItemId, cancellationToken);
        }
        else
        {
            if (document.FileAttachment == null || document.FileAttachment.AccessScope != FileAccessScope.DOCUMENT_PRIVATE)
                return AppResponse<DocumentFileDownloadResult>.Fail(MessageConstants.Document.NotFound, statusCode: HttpStatusCode.NotFound);

            stream = await fileService.GetFileStreamAsync(document.FileAttachment, cancellationToken);
        }

        if (ReferenceEquals(stream, Stream.Null))
            return AppResponse<DocumentFileDownloadResult>.Fail(MessageConstants.Document.NotFound, statusCode: HttpStatusCode.NotFound);

        var fileName = !string.IsNullOrWhiteSpace(document.FileName)
            ? document.FileName
            : (document.FileAttachment?.FileName ?? $"document-{document.Id}");
        var contentType = !string.IsNullOrWhiteSpace(document.ContentType)
            ? document.ContentType
            : (!string.IsNullOrWhiteSpace(document.FileAttachment?.ContentType)
                ? document.FileAttachment.ContentType
                : "application/octet-stream");
        var size = document.FileSize > 0 ? document.FileSize : (document.FileAttachment?.Size ?? 0);

        return AppResponse<DocumentFileDownloadResult>.Success(new DocumentFileDownloadResult
        {
            Stream = stream,
            FileName = fileName,
            ContentType = contentType,
            Size = size
        });
    }
}
