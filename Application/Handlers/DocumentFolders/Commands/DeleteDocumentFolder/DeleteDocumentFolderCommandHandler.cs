using System.Net;
using Application.Common.Constants;
using Application.Common.Models;
using Application.Handlers.Documents.Helpers;
using Application.Interfaces.Repositories.Business;
using Application.Interfaces.Services;
using Domain.Enums;
using MediatR;

namespace Application.Handlers.DocumentFolders.Commands.DeleteDocumentFolder;

public class DeleteDocumentFolderCommandHandler(
    IDocumentFolderRepository folderRepository,
    ICurrentUserService currentUserService)
    : IRequestHandler<DeleteDocumentFolderCommand, AppResponse>
{
    public async Task<AppResponse> Handle(DeleteDocumentFolderCommand request, CancellationToken cancellationToken)
    {
        var userMaxLevel = DocumentAccessHelper.GetUserMaxLevel(currentUserService);
        var folder = await folderRepository.FirstOrDefaultAsync(
            predicate: x => x.Id == request.Id,
            cancellationToken: cancellationToken);

        if (folder == null)
            return AppResponse.Fail(MessageConstants.Document.FolderNotFound, statusCode: HttpStatusCode.NotFound);

        var allFolders = await folderRepository.GetAllOrderedAsync(cancellationToken);
        var effectiveLevels = DocumentAccessHelper.ComputeEffectiveLevels(allFolders);
        var effectiveLevel = effectiveLevels.GetValueOrDefault(folder.Id, folder.AccessLevel);

        if (!userMaxLevel.CanAccess(effectiveLevel))
            return AppResponse.Fail(MessageConstants.Document.FolderAccessDenied, statusCode: HttpStatusCode.Forbidden);

        if (await folderRepository.HasChildFoldersAsync(folder.Id, cancellationToken))
            return AppResponse.Fail(MessageConstants.Document.FolderHasChildren, statusCode: HttpStatusCode.Conflict);

        if (await folderRepository.HasDocumentsAsync(folder.Id, cancellationToken))
            return AppResponse.Fail(MessageConstants.Document.FolderHasDocuments, statusCode: HttpStatusCode.Conflict);

        folderRepository.Remove(folder);
        await folderRepository.SaveChangesAsync(cancellationToken);

        return AppResponse.Success(MessageConstants.MessageResponse.Success);
    }
}
