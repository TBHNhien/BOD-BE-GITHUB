using Application.Common.Helpers;
using Application.Common.Models;
using Application.Handlers.DocumentFolders.DTOs;
using Application.Handlers.Documents.Helpers;
using Application.Interfaces.Repositories.Business;
using Application.Interfaces.Services;
using Domain.Enums;
using MediatR;

namespace Application.Handlers.DocumentFolders.Queries.GetDocumentFolders;

public class GetDocumentFoldersQueryHandler(
    IDocumentFolderRepository folderRepository,
    ICompanyDocumentRepository documentRepository,
    ICurrentUserService currentUserService,
    ISharePointDocumentClient sharePointClient)
    : IRequestHandler<GetDocumentFoldersQuery, AppResponse<List<DocumentFolderResponse>>>
{
    public async Task<AppResponse<List<DocumentFolderResponse>>> Handle(
        GetDocumentFoldersQuery request,
        CancellationToken cancellationToken)
    {
        var userMaxLevel = DocumentAccessHelper.GetUserMaxLevel(currentUserService);
        var allowedLevels = userMaxLevel.GetAllowedLevels();
        var isSharePointEnabled = await sharePointClient.IsUserEnabledAsync(cancellationToken);

        var allFolders = await folderRepository.GetAllOrderedAsync(cancellationToken);
        if (!isSharePointEnabled)
            allFolders = allFolders.Where(f => f.Source != DocumentSource.SHAREPOINT).ToList();
        var effectiveLevels = DocumentAccessHelper.ComputeEffectiveLevels(allFolders);
        var effectiveLanguages = DocumentAccessHelper.ComputeEffectiveLanguages(allFolders);
        var accessibleIds = DocumentAccessHelper.GetAccessibleFolderIds(
            allFolders,
            userMaxLevel,
            activeOnly: request.IsActive == true);

        var countsByFolder = await documentRepository.GetAccessibleDocumentCountsByFolderAsync(
            allowedLevels,
            request.IsActive,
            excludeSharePoint: !isSharePointEnabled,
            cancellationToken: cancellationToken);

        var byId = allFolders.ToDictionary(f => f.Id);
        var searchNorm = SearchNormalizer.Normalize(request.Q);

        var filtered = allFolders
            .Where(f => accessibleIds.Contains(f.Id))
            .Where(f => !request.IsActive.HasValue || f.IsActive == request.IsActive.Value)
            .Where(f => !request.ParentId.HasValue || f.ParentId == request.ParentId.Value)
            .Where(f => !request.AccessLevel.HasValue || f.AccessLevel == request.AccessLevel.Value)
            .Where(f => !request.Source.HasValue || f.Source == request.Source.Value)
            .Where(f => string.IsNullOrEmpty(searchNorm)
                        || SearchNormalizer.Normalize(f.Name).Contains(searchNorm, StringComparison.Ordinal)
                        || SearchNormalizer.Normalize(f.Code).Contains(searchNorm, StringComparison.Ordinal)
                        || SearchNormalizer.Normalize(f.Description).Contains(searchNorm, StringComparison.Ordinal))
            .Select(f =>
            {
                var parentName = f.ParentId.HasValue && byId.TryGetValue(f.ParentId.Value, out var parent)
                    ? parent.Name
                    : null;
                var subtreeIds = DocumentAccessHelper.GetSubtreeFolderIds(allFolders, f.Id, accessibleIds);
                var directCount = countsByFolder.GetValueOrDefault(f.Id, 0);
                var totalCount = subtreeIds.Sum(id => countsByFolder.GetValueOrDefault(id, 0));

                return DocumentFolderResponse.FromEntity(
                    f,
                    parentName,
                    effectiveLevels.GetValueOrDefault(f.Id, f.AccessLevel),
                    effectiveLanguages[f.Id],
                    directCount,
                    totalCount);
            })
            .ToList();

        return AppResponse<List<DocumentFolderResponse>>.Success(filtered);
    }
}
