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
using Microsoft.Extensions.Logging;

namespace Application.Handlers.Projects.Commands.UploadProjectDocuments;

public class UploadProjectDocumentsCommandHandler(IProjectRepository projects, IProjectDossierRepository dossier,
    IFileAttachmentRepository files, IFileService storage, ICurrentUserService currentUser, IDateTimeService clock,
    IUnitOfWork uow, ILogger<UploadProjectDocumentsCommandHandler> logger)
    : IRequestHandler<UploadProjectDocumentsCommand, AppResponse<ProjectDocumentUploadResponse>>
{
    public async Task<AppResponse<ProjectDocumentUploadResponse>> Handle(UploadProjectDocumentsCommand request, CancellationToken cancellationToken)
    {
        var stage = "HASH_PAYLOAD";
        var uploaded = new List<FileAttachment>();
        try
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

            stage = "CHECK_PRECONDITIONS";
            if (currentUser.UserId is not { } actor || !await dossier.UserExistsAsync(actor, cancellationToken))
                throw new ProjectDossierException(401, MessageConstants.ProjectDossier.UpdaterNotIdentified);

            var existingProject = await projects.FirstOrDefaultAsync(
                predicate: p => p.Id == request.ProjectId,
                asNoTracking: true,
                cancellationToken: cancellationToken)
                ?? throw new ProjectDossierException(404, MessageConstants.ProjectDossier.ProjectNotFound);

            var existingBatch = await dossier.GetUploadBatchAsync(existingProject.Id, request.OperationId, cancellationToken);
            if (existingBatch != null)
            {
                if (existingBatch.CreatedByUserId != actor) throw new ProjectDossierException(403, MessageConstants.ProjectDossier.CorrectionPermissionRequired);
                if (existingBatch.PayloadHash != payloadHash) throw new ProjectDossierException(409, MessageConstants.ProjectDossier.UploadOperationConflict);
                var ids = existingBatch.FileIds.Select(x => checked((ulong)x)).ToArray();
                var existing = await files.GetAllAsync(predicate: f => ids.Contains(f.Id) && f.OwnerProjectId == existingProject.Id, asNoTracking: true, cancellationToken: cancellationToken);
                return AppResponse<ProjectDocumentUploadResponse>.Success(new(existingProject.Revision, existing.Select(f => ProjectDossierMapper.File(existingProject.Id, f)).ToList()));
            }

            stage = "WRITE_STORAGE";
            foreach (var file in request.Files)
            {
                await using var stream = file.OpenReadStream();
                var contentType = OfficeUploadValidation.GetContentType(file.FileName) ?? file.ContentType;
                var uploadedFile = await storage.UploadFileAsync(stream, Path.GetFileName(file.FileName), contentType,
                    StorageTypeEnum.ProjectPrivate, cancellationToken: cancellationToken);
                uploadedFile.AccessScope = FileAccessScope.PROJECT_PRIVATE;
                uploadedFile.OwnerProjectId = existingProject.Id;
                uploaded.Add(uploadedFile);
            }

            var reusedExistingBatch = false;
            stage = "BEGIN_TRANSACTION";
            var response = await uow.ExecuteInTransactionAsync(async ct =>
            {
                stage = "LOAD_PROJECT";
                var project = await projects.GetForUpdateAsync(request.ProjectId, false, false, ct)
                    ?? throw new ProjectDossierException(404, MessageConstants.ProjectDossier.ProjectNotFound);

                stage = "CHECK_ACTOR";
                if (!await dossier.UserExistsAsync(actor, ct))
                    throw new ProjectDossierException(401, MessageConstants.ProjectDossier.UpdaterNotIdentified);

                stage = "LOAD_UPLOAD_BATCH";
                var batch = await dossier.GetUploadBatchAsync(project.Id, request.OperationId, ct);
                if (batch != null)
                {
                    if (batch.CreatedByUserId != actor) throw new ProjectDossierException(403, MessageConstants.ProjectDossier.CorrectionPermissionRequired);
                    if (batch.PayloadHash != payloadHash) throw new ProjectDossierException(409, MessageConstants.ProjectDossier.UploadOperationConflict);
                    var ids = batch.FileIds.Select(x => checked((ulong)x)).ToArray();
                    var existing = await files.GetAllAsync(predicate: f => ids.Contains(f.Id) && f.OwnerProjectId == project.Id, asNoTracking: true, cancellationToken: ct);
                    reusedExistingBatch = true;
                    return AppResponse<ProjectDocumentUploadResponse>.Success(new(project.Revision, existing.Select(f => ProjectDossierMapper.File(project.Id, f)).ToList()));
                }

                // Staging private files does not change the project dossier or its revision.
                stage = "SAVE_FILE_ATTACHMENTS";
                files.AddRange(uploaded);
                await files.SaveChangesAsync(ct);

                stage = "SAVE_UPLOAD_BATCH";
                dossier.AddUploadBatch(new ProjectDocumentUploadBatch
                {
                    ProjectId = project.Id,
                    OperationId = request.OperationId,
                    PayloadHash = payloadHash,
                    FileIds = uploaded.Select(f => checked((long)f.Id)).ToArray(),
                    CreatedByUserId = actor,
                    RecordedAt = clock.UtcNow
                });
                var uploadedResponse = uploaded.Select(f => ProjectDossierMapper.File(project.Id, f)).ToList();
                stage = "COMMIT_TRANSACTION";
                return AppResponse<ProjectDocumentUploadResponse>.Success(new(project.Revision, uploadedResponse), statusCode: HttpStatusCode.Created);
            }, cancellationToken: cancellationToken);

            if (reusedExistingBatch)
                await TryCleanupUploadedFilesAsync(uploaded);

            return response;
        }
        catch (ProjectDossierException)
        {
            await TryCleanupUploadedFilesAsync(uploaded);
            throw;
        }
        catch (OperationCanceledException)
        {
            await TryCleanupUploadedFilesAsync(uploaded);
            throw;
        }
        catch (Exception ex)
        {
            await TryCleanupUploadedFilesAsync(uploaded);
            logger.LogError(ex, "Upload project documents failed at stage {Stage} for project {ProjectId}", stage, request.ProjectId);
            throw new ProjectDossierException(500, BuildDiagnosticMessage(stage, ex));
        }
    }

    private async Task TryCleanupUploadedFilesAsync(List<FileAttachment> uploaded)
    {
        foreach (var file in uploaded)
        {
            try
            {
                await storage.DeleteFileAsync(file, CancellationToken.None);
            }
            catch (Exception cleanupEx)
            {
                logger.LogWarning(cleanupEx, "Failed to cleanup staged private file {FilePath}", file.FilePath);
            }
        }
    }

    private static string BuildDiagnosticMessage(string stage, Exception ex)
    {
        var dbError = FindDatabaseError(ex);
        if (dbError != null)
            return Truncate($"[UPLOAD_STAGE:{stage}] {dbError}");

        var message = ex switch
        {
            UnauthorizedAccessException => $"[UPLOAD_STAGE:{stage}] Storage access denied (UnauthorizedAccessException). Check write permissions for ProjectDocumentsPath or /app/project-documents.",
            DirectoryNotFoundException => $"[UPLOAD_STAGE:{stage}] Storage directory not found (DirectoryNotFoundException): {ex.Message}",
            IOException => $"[UPLOAD_STAGE:{stage}] Storage I/O error ({ex.GetType().Name}): {ex.Message}",
            ArgumentException => $"[UPLOAD_STAGE:{stage}] Invalid argument/configuration ({ex.GetType().Name}): {ex.Message}",
            _ => ex.InnerException != null
                ? $"[UPLOAD_STAGE:{stage}] {ex.GetType().Name}: {ex.Message} | Inner={ex.InnerException.GetType().Name}: {ex.InnerException.Message}"
                : $"[UPLOAD_STAGE:{stage}] {ex.GetType().Name}: {ex.Message}"
        };

        return Truncate(message);
    }

    private static string? FindDatabaseError(Exception ex)
    {
        for (var current = ex; current != null; current = current.InnerException)
        {
            var type = current.GetType();
            var sqlState = type.GetProperty("SqlState")?.GetValue(current) as string;
            if (string.IsNullOrWhiteSpace(sqlState)) continue;

            var table = type.GetProperty("TableName")?.GetValue(current) as string;
            var column = type.GetProperty("ColumnName")?.GetValue(current) as string;
            var constraint = type.GetProperty("ConstraintName")?.GetValue(current) as string;
            var messageText = type.GetProperty("MessageText")?.GetValue(current) as string ?? current.Message;

            var parts = new List<string> { $"SqlState={sqlState}" };
            if (!string.IsNullOrWhiteSpace(table)) parts.Add($"Table={table}");
            if (!string.IsNullOrWhiteSpace(column)) parts.Add($"Column={column}");
            if (!string.IsNullOrWhiteSpace(constraint)) parts.Add($"Constraint={constraint}");
            if (!string.IsNullOrWhiteSpace(messageText)) parts.Add($"Message={messageText}");
            return $"Database error ({string.Join(", ", parts)})";
        }

        return null;
    }

    private static string Truncate(string value, int maxLength = 500) =>
        value.Length <= maxLength ? value : value[..maxLength] + "...";
}
