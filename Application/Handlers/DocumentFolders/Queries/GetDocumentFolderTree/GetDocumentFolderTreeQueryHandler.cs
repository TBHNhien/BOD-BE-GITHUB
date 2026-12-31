using Application.Common.Extensions;
using Application.Common.Models;
using Application.Handlers.DocumentFolders.DTOs;
using Application.Handlers.Documents.Helpers;
using Application.Interfaces.Repositories.Business;
using Application.Interfaces.Services;
using Domain.Enums;
using MediatR;

namespace Application.Handlers.DocumentFolders.Queries.GetDocumentFolderTree;

public class GetDocumentFolderTreeQueryHandler(
    IDocumentFolderRepository folderRepository,
    ICompanyDocumentRepository documentRepository,
    ICurrentUserService currentUserService,
    ISharePointDocumentClient sharePointClient)
    : IRequestHandler<GetDocumentFolderTreeQuery, AppResponse<List<DocumentFolderTreeNodeResponse>>>
{
    public async Task<AppResponse<List<DocumentFolderTreeNodeResponse>>> Handle(
        GetDocumentFolderTreeQuery request,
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

        var visibleFolders = allFolders
            .Where(f => accessibleIds.Contains(f.Id) && (!request.IsActive.HasValue || f.IsActive == request.IsActive.Value))
            .ToList();

        var countsByFolder = await documentRepository.GetAccessibleDocumentCountsByFolderAsync(
            allowedLevels,
            request.IsActive,
            excludeSharePoint: !isSharePointEnabled,
            languageFilter: DocumentLanguageFilter.Create(request.Language, effectiveLanguages),
            cancellationToken: cancellationToken);

        var byId = visibleFolders.ToDictionary(f => f.Id);
        var nodesById = visibleFolders.ToDictionary(
            f => f.Id,
            f =>
            {
                var directCount = countsByFolder.GetValueOrDefault(f.Id, 0);
                var parentName = f.ParentId.HasValue && byId.TryGetValue(f.ParentId.Value, out var parent)
                    ? parent.Name
                    : null;

                return new DocumentFolderTreeNodeResponse
                {
                    Id = f.Id,
                    ParentId = f.ParentId,
                    ParentName = parentName,
                    Code = f.Code,
                    Name = f.Name,
                    Description = f.Description,
                    Icon = f.Icon,
                    Source = f.Source,
                    AccessLevel = f.AccessLevel,
                    AccessLevelLabel = f.AccessLevel.GetLocalizedDisplayLabel(),
                    EffectiveAccessLevel = effectiveLevels.GetValueOrDefault(f.Id, f.AccessLevel),
                    Language = f.Language,
                    EffectiveLanguage = effectiveLanguages[f.Id],
                    ExternalWebUrl = f.ExternalWebUrl,
                    LastSyncedAt = f.LastSyncedAt,
                    SortOrder = f.SortOrder,
                    IsActive = f.IsActive,
                    DirectDocumentCount = directCount,
                    TotalDocumentCount = directCount,
                    CreatedAt = f.CreatedAt,
                    UpdatedAt = f.LastModifiedAt ?? f.CreatedAt
                };
            });

        var roots = new List<DocumentFolderTreeNodeResponse>();
        foreach (var folder in visibleFolders)
        {
            var node = nodesById[folder.Id];
            if (folder.ParentId.HasValue && nodesById.TryGetValue(folder.ParentId.Value, out var parentNode))
                parentNode.Children.Add(node);
            else
                roots.Add(node);
        }

        foreach (var root in roots)
            AccumulateTotals(root);

        if (request.Language.HasValue)
            KeepLanguage(roots, request.Language.Value);

        return AppResponse<List<DocumentFolderTreeNodeResponse>>.Success(roots);
    }

    /// <summary>Drops branches holding neither a folder nor a document of the language; parents of a match stay so it can be reached.</summary>
    private static void KeepLanguage(List<DocumentFolderTreeNodeResponse> nodes, DocumentLanguage language)
    {
        foreach (var node in nodes)
            KeepLanguage(node.Children, language);
        nodes.RemoveAll(n => n.Children.Count == 0 && n.TotalDocumentCount == 0 && n.EffectiveLanguage != language);
    }

    private static int AccumulateTotals(DocumentFolderTreeNodeResponse node)
    {
        var total = node.DirectDocumentCount;
        foreach (var child in node.Children)
            total += AccumulateTotals(child);
        node.TotalDocumentCount = total;
        return total;
    }
}
