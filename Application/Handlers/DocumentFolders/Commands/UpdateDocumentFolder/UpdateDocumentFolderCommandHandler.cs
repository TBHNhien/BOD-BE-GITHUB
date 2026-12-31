using System.Net;
using Application.Common.Constants;
using Application.Common.Models;
using Application.Handlers.DocumentFolders.DTOs;
using Application.Handlers.Documents.Helpers;
using Application.Interfaces.Repositories.Business;
using Application.Interfaces.Services;
using Domain.Enums;
using MediatR;

namespace Application.Handlers.DocumentFolders.Commands.UpdateDocumentFolder;

public class UpdateDocumentFolderCommandHandler(
    IDocumentFolderRepository folderRepository,
    ICurrentUserService currentUserService)
    : IRequestHandler<UpdateDocumentFolderCommand, AppResponse<DocumentFolderResponse>>
{
    public async Task<AppResponse<DocumentFolderResponse>> Handle(
        UpdateDocumentFolderCommand request,
        CancellationToken cancellationToken)
    {
        var userMaxLevel = DocumentAccessHelper.GetUserMaxLevel(currentUserService);
        if (!userMaxLevel.CanAccess(request.AccessLevel))
        {
            return AppResponse<DocumentFolderResponse>.Fail(
                MessageConstants.Document.AccessLevelExceedsUser,
                statusCode: HttpStatusCode.Forbidden);
        }

        var folder = await folderRepository.FirstOrDefaultAsync(
            predicate: x => x.Id == request.Id,
            cancellationToken: cancellationToken);

        if (folder == null)
            return AppResponse<DocumentFolderResponse>.Fail(MessageConstants.Document.FolderNotFound, statusCode: HttpStatusCode.NotFound);

        var allFolders = await folderRepository.GetAllOrderedAsync(cancellationToken);
        var effectiveLevels = DocumentAccessHelper.ComputeEffectiveLevels(allFolders);
        var currentEffectiveLevel = effectiveLevels.GetValueOrDefault(folder.Id, folder.AccessLevel);

        if (!userMaxLevel.CanAccess(currentEffectiveLevel))
            return AppResponse<DocumentFolderResponse>.Fail(MessageConstants.Document.FolderAccessDenied, statusCode: HttpStatusCode.Forbidden);

        string? parentName = null;
        var newEffectiveLevel = request.AccessLevel;
        var parentLanguage = DocumentLanguage.NONE;

        if (request.ParentId.HasValue)
        {
            if (DocumentAccessHelper.WouldCreateCycle(allFolders, folder.Id, request.ParentId.Value))
            {
                return AppResponse<DocumentFolderResponse>.Fail(
                    MessageConstants.Document.FolderCycleDetected,
                    statusCode: HttpStatusCode.BadRequest);
            }

            var parent = allFolders.FirstOrDefault(f => f.Id == request.ParentId.Value);
            if (parent == null)
            {
                return AppResponse<DocumentFolderResponse>.Fail(
                    MessageConstants.Document.FolderParentInvalid,
                    statusCode: HttpStatusCode.BadRequest);
            }

            var parentEffectiveLevel = effectiveLevels.GetValueOrDefault(parent.Id, parent.AccessLevel);
            if (!userMaxLevel.CanAccess(parentEffectiveLevel))
            {
                return AppResponse<DocumentFolderResponse>.Fail(
                    MessageConstants.Document.FolderAccessDenied,
                    statusCode: HttpStatusCode.Forbidden);
            }

            parentName = parent.Name;
            parentLanguage = DocumentAccessHelper.ComputeEffectiveLanguages(allFolders)[parent.Id];
            if ((int)parentEffectiveLevel > (int)newEffectiveLevel)
                newEffectiveLevel = parentEffectiveLevel;
        }

        folder.ParentId = request.ParentId;
        folder.Name = request.Name;
        folder.Description = request.Description;
        folder.Icon = request.Icon;
        folder.AccessLevel = request.AccessLevel;
        if (request.Language.HasValue)
            folder.Language = request.Language.Value;
        folder.SortOrder = request.SortOrder;
        folder.IsActive = request.IsActive;

        folderRepository.Update(folder);
        await folderRepository.SaveChangesAsync(cancellationToken);

        return AppResponse<DocumentFolderResponse>.Success(
            DocumentFolderResponse.FromEntity(folder, parentName, newEffectiveLevel, parentLanguage),
            MessageConstants.MessageResponse.Success);
    }
}
