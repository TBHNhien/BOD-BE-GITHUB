using Application.Common.Constants;
using System.Net;
using Application.Common.Models;
using Application.Handlers.Projects.DTOs;
using Application.Handlers.Projects.Services;
using Application.Interfaces.Persistence;
using Application.Interfaces.Repositories.Business;
using Application.Interfaces.Repositories.System;
using Application.Interfaces.Services;
using Domain.Entities.System;
using Domain.Enums;
using Domain.Exceptions;
using MediatR;

namespace Application.Handlers.Projects.Commands.UploadProjectDocuments;

public class UploadProjectDocumentsCommandHandler(IProjectRepository projects, IProjectDossierRepository dossier,
    IFileAttachmentRepository files, IFileService storage, ICurrentUserService currentUser, IDateTimeService clock, IUnitOfWork uow)
    : IRequestHandler<UploadProjectDocumentsCommand, AppResponse<ProjectDocumentUploadResponse>>
{
    public async Task<AppResponse<ProjectDocumentUploadResponse>> Handle(UploadProjectDocumentsCommand request, CancellationToken cancellationToken)
    {
        var uploaded = new List<FileAttachment>();
        try
        {
            return await uow.ExecuteInTransactionAsync(async ct =>
            {
                var project = await projects.GetForUpdateAsync(request.ProjectId, false, false, ct)
                    ?? throw new ProjectDossierException(404, MessageConstants.ProjectDossier.ProjectNotFound);
                if (project.Revision != request.ExpectedProjectRevision) throw new ProjectDossierException(409, MessageConstants.ProjectDossier.ProjectChangedReload);
                if (currentUser.UserId is not { } actor || !await dossier.UserExistsAsync(actor, ct))
                    throw new ProjectDossierException(401, MessageConstants.ProjectDossier.UpdaterNotIdentified);
                foreach (var file in request.Files)
                {
                    await using var stream = file.OpenReadStream();
                    var uploadedFile = await storage.UploadFileAsync(stream, Path.GetFileName(file.FileName), file.ContentType,
                        StorageTypeEnum.ProjectPrivate, cancellationToken: ct);
                    uploadedFile.AccessScope = FileAccessScope.PROJECT_PRIVATE; uploadedFile.OwnerProjectId = project.Id;
                    uploaded.Add(uploadedFile);
                }
                files.AddRange(uploaded); project.Revision++;
                await files.SaveChangesAsync(ct);
                var response = uploaded.Select(f => ProjectDossierMapper.File(project.Id, f, ProjectDocumentFileRole.SUPPORTING, null, actor, clock.UtcNow)).ToList();
                return AppResponse<ProjectDocumentUploadResponse>.Success(new(project.Revision, response), statusCode: HttpStatusCode.Created);
            }, cancellationToken: cancellationToken);
        }
        catch
        {
            foreach (var file in uploaded) await storage.DeleteFileAsync(file, CancellationToken.None);
            throw;
        }
    }
}
