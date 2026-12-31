using Application.Common.Models;
using Application.Handlers.Documents.DTOs;
using Application.Handlers.Documents.Helpers;
using Application.Interfaces.Paginate;
using Application.Interfaces.Repositories.Business;
using Application.Interfaces.Services;
using Domain.Enums;
using MediatR;

namespace Application.Handlers.Documents.Queries.GetDocuments;

public class GetDocumentsQueryHandler(
    ICompanyDocumentRepository documentRepository,
    IDocumentFolderRepository folderRepository,
    ICurrentUserService currentUserService,
    ISharePointDocumentClient sharePointClient)
    : IRequestHandler<GetDocumentsQuery, AppResponse<IPaginate<DocumentResponse>>>
{
    public async Task<AppResponse<IPaginate<DocumentResponse>>> Handle(
        GetDocumentsQuery request,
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
        var accessibleFolderIds = DocumentAccessHelper.GetAccessibleFolderIds(
            allFolders,
            userMaxLevel,
            activeOnly: request.IsActive == true);

        HashSet<ulong> targetFolderIds;
        if (request.FolderId.HasValue)
        {
            targetFolderIds = request.IncludeSubFolders
                ? DocumentAccessHelper.GetSubtreeFolderIds(allFolders, request.FolderId.Value, accessibleFolderIds)
                : accessibleFolderIds.Contains(request.FolderId.Value)
                    ? [request.FolderId.Value]
                    : [];
        }
        else
        {
            targetFolderIds = accessibleFolderIds;
        }

        var paged = await documentRepository.GetPagedAsync(
            targetFolderIds,
            allowedLevels,
            request.Q,
            request.FileType,
            request.AccessLevel,
            request.AllowAiRead,
            request.Source,
            request.IsActive,
            request.Page,
            request.PageSize,
            request.SortBy,
            request.SortDir,
            excludeSharePoint: !isSharePointEnabled,
            languageFilter: DocumentLanguageFilter.Create(request.Language, effectiveLanguages),
            cancellationToken: cancellationToken);

        var mapped = new MappedPaginate<DocumentResponse>
        {
            Page = paged.Page,
            Size = paged.Size,
            Total = paged.Total,
            TotalPages = paged.TotalPages,
            Items = paged.Items
                .Select(d => DocumentResponse.FromEntity(
                    d,
                    effectiveLevels.GetValueOrDefault(d.FolderId, DocumentAccessLevel.ALL),
                    effectiveLanguages.GetValueOrDefault(d.FolderId)))
                .ToList()
        };

        return AppResponse<IPaginate<DocumentResponse>>.Success(mapped);
    }

    private sealed class MappedPaginate<T> : IPaginate<T>
    {
        public int Size { get; set; }
        public int Page { get; set; }
        public int Total { get; set; }
        public int TotalPages { get; set; }
        public IList<T> Items { get; set; } = [];
    }
}
