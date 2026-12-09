using System.Security.Cryptography;
using System.Text;
using Domain.Entities.Business;
using Application.Common.Constants;
using Application.Common.Helpers;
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
        using var hash = IncrementalHash.CreateHash(HashAlgorithmName.SHA256);
        foreach (var file in request.Files)
        {
            await using var source = file.OpenReadStream();
            var contentHash = await SHA256.HashDataAsync(source, cancellationToken);
            hash.AppendData(Encoding.UTF8.GetBytes(System.Text.Json.JsonSerializer.Serialize(new { file.FileName, file.Length, file.ContentType })));
            hash.AppendData(contentHash);
        }
        var payloadHash = Convert.ToHexString(hash.GetHashAndReset());
        var uploaded = new List<FileAttachment>();
        try
        {
            return await uow.ExecuteInTransactionAsync(async ct =>
            {
                var project = await projects.GetForUpdateAsync(request.ProjectId, false, false, ct)
                    ?? throw new ProjectDossierException(404, MessageConstants.ProjectDossier.ProjectNotFound);

                if (currentUser.UserId is not { } actor || !await dossier.UserExistsAsync(actor, ct))
                    throw new ProjectDossierException(401, MessageConstants.ProjectDossier.UpdaterNotIdentified);
                var batch = await dossier.GetUploadBatchAsync(project.Id, request.OperationId, ct);
                if (batch != null)
                {
                    if (batch.CreatedByUserId != actor) throw new ProjectDossierException(403, MessageConstants.ProjectDossier.CorrectionPermissionRequired);
                    if (batch.PayloadHash != payloadHash) throw new ProjectDossierException(409, MessageConstants.ProjectDossier.UploadOperationConflict);
                    var ids = batch.FileIds.Select(x => checked((ulong)x)).ToArray();
                    var existing = await files.GetAllAsync(predicate: f => ids.Contains(f.Id) && f.OwnerProjectId == project.Id, asNoTracking: true, cancellationToken: ct);
                    return AppResponse<ProjectDocumentUploadResponse>.Success(new(project.Revision, existing.Select(f => ProjectDossierMapper.File(project.Id, f)).ToList()));
                }
                foreach (var file in request.Files)
                {
                    await using var stream = file.OpenReadStream();
                    var contentType = OfficeUploadValidation.GetContentType(file.FileName) ?? file.ContentType;
                    var uploadedFile = await storage.UploadFileAsync(stream, Path.GetFileName(file.FileName), contentType,
                        StorageTypeEnum.ProjectPrivate, cancellationToken: ct);
                    uploadedFile.AccessScope = FileAccessScope.PROJECT_PRIVATE; uploadedFile.OwnerProjectId = project.Id;
                    uploaded.Add(uploadedFile);
                }
                // Staging private files does not change the project dossier or its revision.
                files.AddRange(uploaded);
                await files.SaveChangesAsync(ct);
                dossier.AddUploadBatch(new ProjectDocumentUploadBatch
                {
                    ProjectId = project.Id,
                    OperationId = request.OperationId,
                    PayloadHash = payloadHash,
                    FileIds = uploaded.Select(f => checked((long)f.Id)).ToArray(),
                    CreatedByUserId = actor,
                    RecordedAt = clock.UtcNow
                });
                var response = uploaded.Select(f => ProjectDossierMapper.File(project.Id, f)).ToList();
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
