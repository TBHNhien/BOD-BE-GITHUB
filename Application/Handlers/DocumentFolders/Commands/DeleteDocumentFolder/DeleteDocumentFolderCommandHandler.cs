using System.Net;
using Application.Common.Constants;
using Application.Common.Models;
using Application.Handlers.Documents.Helpers;
using Application.Interfaces.Persistence;
using Application.Interfaces.Repositories.Business;
using Application.Interfaces.Services;
using Domain.Enums;
using MediatR;

namespace Application.Handlers.DocumentFolders.Commands.DeleteDocumentFolder;

public class DeleteDocumentFolderCommandHandler(
    IDocumentFolderRepository folderRepository,
    ICompanyDocumentRepository documentRepository,
    ICurrentUserService currentUserService,
    IUnitOfWork unitOfWork)
    : IRequestHandler<DeleteDocumentFolderCommand, AppResponse>
{
    public async Task<AppResponse> Handle(DeleteDocumentFolderCommand request, CancellationToken cancellationToken)
    {
        var userMaxLevel = DocumentAccessHelper.GetUserMaxLevel(currentUserService);
        var allFolders = await folderRepository.GetAllOrderedAsync(cancellationToken);

        if (allFolders.All(x => x.Id != request.Id))
            return AppResponse.Fail(MessageConstants.Document.FolderNotFound, statusCode: HttpStatusCode.NotFound);

        var effectiveLevels = DocumentAccessHelper.ComputeEffectiveLevels(allFolders);

        var childrenLookup = allFolders
            .Where(f => f.ParentId.HasValue)
            .ToLookup(f => f.ParentId!.Value, f => f.Id);

        var subtreeFolderIds = new HashSet<ulong>();
        var queue = new Queue<ulong>();
        subtreeFolderIds.Add(request.Id);
        queue.Enqueue(request.Id);

        while (queue.Count > 0)
        {
            var currentId = queue.Dequeue();
            foreach (var childId in childrenLookup[currentId])
            {
                if (subtreeFolderIds.Add(childId))
                    queue.Enqueue(childId);
            }
        }

        foreach (var folderId in subtreeFolderIds)
        {
            var folderEffectiveLevel = effectiveLevels.GetValueOrDefault(folderId, DocumentAccessLevel.ALL);
            if (!userMaxLevel.CanAccess(folderEffectiveLevel))
                return AppResponse.Fail(MessageConstants.Document.FolderAccessDenied, statusCode: HttpStatusCode.Forbidden);
        }

        return await unitOfWork.ExecuteInTransactionAsync(async ct =>
        {
            var documentsToDelete = await documentRepository.GetAllAsync(
                predicate: x => subtreeFolderIds.Contains(x.FolderId),
                asNoTracking: false,
                cancellationToken: ct);

            foreach (var document in documentsToDelete)
            {
                var folderEffectiveLevel = effectiveLevels.GetValueOrDefault(document.FolderId, DocumentAccessLevel.ALL);
                var requiredLevel = (int)folderEffectiveLevel > (int)document.AccessLevel
                    ? folderEffectiveLevel
                    : document.AccessLevel;

                if (!userMaxLevel.CanAccess(requiredLevel))
                    return AppResponse.Fail(MessageConstants.Document.AccessDenied, statusCode: HttpStatusCode.Forbidden);
            }

            var foldersToDelete = await folderRepository.GetAllAsync(
                predicate: x => subtreeFolderIds.Contains(x.Id),
                asNoTracking: false,
                cancellationToken: ct);

            if (foldersToDelete.Count == 0)
                return AppResponse.Fail(MessageConstants.Document.FolderNotFound, statusCode: HttpStatusCode.NotFound);

            if (documentsToDelete.Count > 0)
                documentRepository.RemoveRange(documentsToDelete);

            folderRepository.RemoveRange(foldersToDelete);
            await folderRepository.SaveChangesAsync(ct);

            return AppResponse.Success(MessageConstants.MessageResponse.Success);
        }, cancellationToken: cancellationToken);
    }
}
