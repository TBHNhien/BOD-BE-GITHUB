using System.Net;
using Application.Common.Constants;
using Application.Common.Helpers;
using Application.Common.Models;
using Application.Handlers.DocumentFolders.DTOs;
using Application.Handlers.Documents.Helpers;
using Application.Interfaces.Persistence;
using Application.Interfaces.Repositories.Business;
using Application.Interfaces.Services;
using Domain.Entities.Business;
using Domain.Enums;
using MediatR;

namespace Application.Handlers.DocumentFolders.Commands.CreateDocumentFolder;

public class CreateDocumentFolderCommandHandler(
    IDocumentFolderRepository folderRepository,
    ICurrentUserService currentUserService,
    IUnitOfWork unitOfWork)
    : IRequestHandler<CreateDocumentFolderCommand, AppResponse<DocumentFolderResponse>>
{
    public async Task<AppResponse<DocumentFolderResponse>> Handle(
        CreateDocumentFolderCommand request,
        CancellationToken cancellationToken)
    {
        var userMaxLevel = DocumentAccessHelper.GetUserMaxLevel(currentUserService);
        if (!userMaxLevel.CanAccess(request.AccessLevel))
        {
            return AppResponse<DocumentFolderResponse>.Fail(
                MessageConstants.Document.AccessLevelExceedsUser,
                statusCode: HttpStatusCode.Forbidden);
        }

        string? parentName = null;
        var effectiveLevel = request.AccessLevel;
        var parentLanguage = DocumentLanguage.NONE;

        if (request.ParentId.HasValue)
        {
            var allFolders = await folderRepository.GetAllOrderedAsync(cancellationToken);
            var parent = allFolders.FirstOrDefault(f => f.Id == request.ParentId.Value);
            if (parent == null)
            {
                return AppResponse<DocumentFolderResponse>.Fail(
                    MessageConstants.Document.FolderParentInvalid,
                    statusCode: HttpStatusCode.BadRequest);
            }

            var effectiveLevels = DocumentAccessHelper.ComputeEffectiveLevels(allFolders);
            var parentEffectiveLevel = effectiveLevels.GetValueOrDefault(parent.Id, parent.AccessLevel);
            if (!userMaxLevel.CanAccess(parentEffectiveLevel))
            {
                return AppResponse<DocumentFolderResponse>.Fail(
                    MessageConstants.Document.FolderAccessDenied,
                    statusCode: HttpStatusCode.Forbidden);
            }

            parentName = parent.Name;
            parentLanguage = DocumentAccessHelper.ComputeEffectiveLanguages(allFolders)[parent.Id];
            if ((int)parentEffectiveLevel > (int)effectiveLevel)
                effectiveLevel = parentEffectiveLevel;
        }

        return await unitOfWork.ExecuteWithCodeRetryAsync<DocumentFolder, AppResponse<DocumentFolderResponse>>(async ct =>
        {
            var code = await EntityCodeGenerator.GenerateAsync(request.Name, "DOCF", folderRepository.CodeExistsAsync, ct);
            if (code == null)
            {
                return AppResponse<DocumentFolderResponse>.Fail(
                    MessageConstants.Document.FolderCodeConflict,
                    statusCode: HttpStatusCode.Conflict);
            }

            var folder = new DocumentFolder
            {
                ParentId = request.ParentId,
                Code = code,
                Name = request.Name,
                Description = request.Description,
                Icon = request.Icon,
                Source = DocumentSource.MANUAL,
                AccessLevel = request.AccessLevel,
                Language = request.Language ?? DocumentLanguage.NONE,
                SortOrder = request.SortOrder,
                IsActive = request.IsActive
            };

            folderRepository.Add(folder);
            await folderRepository.SaveChangesAsync(ct);

            return AppResponse<DocumentFolderResponse>.Success(
                DocumentFolderResponse.FromEntity(folder, parentName, effectiveLevel, parentLanguage),
                MessageConstants.MessageResponse.Success,
                HttpStatusCode.Created);
        }, cancellationToken: cancellationToken);
    }
}
