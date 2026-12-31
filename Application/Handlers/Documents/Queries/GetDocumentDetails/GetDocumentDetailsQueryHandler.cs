using System.Net;
using Application.Common.Constants;
using Application.Common.Models;
using Application.Handlers.Documents.DTOs;
using Application.Handlers.Documents.Helpers;
using Application.Interfaces.Repositories.Business;
using Application.Interfaces.Services;
using Domain.Enums;
using MediatR;

namespace Application.Handlers.Documents.Queries.GetDocumentDetails;

public class GetDocumentDetailsQueryHandler(
    ICompanyDocumentRepository documentRepository,
    IDocumentFolderRepository folderRepository,
    ICurrentUserService currentUserService,
    ISharePointDocumentClient sharePointClient)
    : IRequestHandler<GetDocumentDetailsQuery, AppResponse<DocumentResponse>>
{
    public async Task<AppResponse<DocumentResponse>> Handle(
        GetDocumentDetailsQuery request,
        CancellationToken cancellationToken)
    {
        var document = await documentRepository.GetWithDetailsAsync(request.Id, cancellationToken);
        if (document == null)
            return AppResponse<DocumentResponse>.Fail(MessageConstants.Document.NotFound, statusCode: HttpStatusCode.NotFound);

        if (document.Source == DocumentSource.SHAREPOINT && !await sharePointClient.IsUserEnabledAsync(cancellationToken))
            return AppResponse<DocumentResponse>.Fail(MessageConstants.Document.NotFound, statusCode: HttpStatusCode.NotFound);

        var userMaxLevel = DocumentAccessHelper.GetUserMaxLevel(currentUserService);
        var allFolders = await folderRepository.GetAllOrderedAsync(cancellationToken);
        var effectiveLevels = DocumentAccessHelper.ComputeEffectiveLevels(allFolders);
        var folderEffectiveLevel = effectiveLevels.GetValueOrDefault(document.FolderId, DocumentAccessLevel.ALL);
        var requiredLevel = (int)folderEffectiveLevel > (int)document.AccessLevel ? folderEffectiveLevel : document.AccessLevel;

        if (!userMaxLevel.CanAccess(requiredLevel))
            return AppResponse<DocumentResponse>.Fail(MessageConstants.Document.AccessDenied, statusCode: HttpStatusCode.Forbidden);

        var folderLanguage = DocumentAccessHelper.ComputeEffectiveLanguages(allFolders).GetValueOrDefault(document.FolderId);
        return AppResponse<DocumentResponse>.Success(DocumentResponse.FromEntity(document, folderEffectiveLevel, folderLanguage));
    }
}
