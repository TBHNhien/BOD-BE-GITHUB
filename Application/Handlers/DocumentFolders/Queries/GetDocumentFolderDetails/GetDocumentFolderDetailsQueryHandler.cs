using System.Net;
using Application.Common.Constants;
using Application.Common.Models;
using Application.Handlers.DocumentFolders.DTOs;
using Application.Handlers.Documents.Helpers;
using Application.Interfaces.Repositories.Business;
using Application.Interfaces.Services;
using Domain.Enums;
using MediatR;

namespace Application.Handlers.DocumentFolders.Queries.GetDocumentFolderDetails;

public class GetDocumentFolderDetailsQueryHandler(
    IDocumentFolderRepository folderRepository,
    ICompanyDocumentRepository documentRepository,
    ICurrentUserService currentUserService,
    ISharePointDocumentClient sharePointClient)
    : IRequestHandler<GetDocumentFolderDetailsQuery, AppResponse<DocumentFolderResponse>>
{
    public async Task<AppResponse<DocumentFolderResponse>> Handle(
        GetDocumentFolderDetailsQuery request,
        CancellationToken cancellationToken)
    {
        var userMaxLevel = DocumentAccessHelper.GetUserMaxLevel(currentUserService);
        var isSharePointEnabled = await sharePointClient.IsUserEnabledAsync(cancellationToken);
        var allFolders = await folderRepository.GetAllOrderedAsync(cancellationToken);
        if (!isSharePointEnabled)
            allFolders = allFolders.Where(f => f.Source != DocumentSource.SHAREPOINT).ToList();
        var folder = allFolders.FirstOrDefault(f => f.Id == request.Id);

        if (folder == null)
            return AppResponse<DocumentFolderResponse>.Fail(MessageConstants.Document.FolderNotFound, statusCode: HttpStatusCode.NotFound);

        var effectiveLevels = DocumentAccessHelper.ComputeEffectiveLevels(allFolders);
        var effectiveLevel = effectiveLevels.GetValueOrDefault(folder.Id, folder.AccessLevel);
        if (!userMaxLevel.CanAccess(effectiveLevel))
            return AppResponse<DocumentFolderResponse>.Fail(MessageConstants.Document.FolderAccessDenied, statusCode: HttpStatusCode.Forbidden);

        var accessibleIds = DocumentAccessHelper.GetAccessibleFolderIds(allFolders, userMaxLevel);
        var subtreeIds = DocumentAccessHelper.GetSubtreeFolderIds(allFolders, folder.Id, accessibleIds);
        var countsByFolder = await documentRepository.GetAccessibleDocumentCountsByFolderAsync(
            userMaxLevel.GetAllowedLevels(),
            isActive: null,
            excludeSharePoint: !isSharePointEnabled,
            cancellationToken: cancellationToken);

        var parentName = folder.ParentId.HasValue
            ? allFolders.FirstOrDefault(f => f.Id == folder.ParentId.Value)?.Name
            : null;
        var effectiveLanguage = DocumentAccessHelper.ComputeEffectiveLanguages(allFolders)[folder.Id];
        var directCount = countsByFolder.GetValueOrDefault(folder.Id, 0);
        var totalCount = subtreeIds.Sum(id => countsByFolder.GetValueOrDefault(id, 0));

        return AppResponse<DocumentFolderResponse>.Success(
            DocumentFolderResponse.FromEntity(folder, parentName, effectiveLevel, effectiveLanguage, directCount, totalCount));
    }
}
