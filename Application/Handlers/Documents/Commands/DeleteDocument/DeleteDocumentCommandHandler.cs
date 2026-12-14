using System.Net;
using Application.Common.Constants;
using Application.Common.Models;
using Application.Handlers.Documents.Helpers;
using Application.Interfaces.Repositories.Business;
using Application.Interfaces.Services;
using Domain.Enums;
using MediatR;

namespace Application.Handlers.Documents.Commands.DeleteDocument;

public class DeleteDocumentCommandHandler(
    ICompanyDocumentRepository documentRepository,
    IDocumentFolderRepository folderRepository,
    ICurrentUserService currentUserService)
    : IRequestHandler<DeleteDocumentCommand, AppResponse>
{
    public async Task<AppResponse> Handle(DeleteDocumentCommand request, CancellationToken cancellationToken)
    {
        var document = await documentRepository.FirstOrDefaultAsync(
            predicate: x => x.Id == request.Id,
            cancellationToken: cancellationToken);

        if (document == null)
            return AppResponse.Fail(MessageConstants.Document.NotFound, statusCode: HttpStatusCode.NotFound);

        var userMaxLevel = DocumentAccessHelper.GetUserMaxLevel(currentUserService);
        var allFolders = await folderRepository.GetAllOrderedAsync(cancellationToken);
        var effectiveLevels = DocumentAccessHelper.ComputeEffectiveLevels(allFolders);
        var folderEffectiveLevel = effectiveLevels.GetValueOrDefault(document.FolderId, DocumentAccessLevel.ALL);
        var requiredLevel = (int)folderEffectiveLevel > (int)document.AccessLevel ? folderEffectiveLevel : document.AccessLevel;

        if (!userMaxLevel.CanAccess(requiredLevel))
            return AppResponse.Fail(MessageConstants.Document.AccessDenied, statusCode: HttpStatusCode.Forbidden);

        documentRepository.Remove(document);
        await documentRepository.SaveChangesAsync(cancellationToken);

        return AppResponse.Success(MessageConstants.MessageResponse.Success);
    }
}
