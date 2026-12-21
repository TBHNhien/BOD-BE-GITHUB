using System.Net;
using Application.Common.Constants;
using Application.Common.Helpers;
using Application.Common.Models;
using Application.Handlers.Documents.DTOs;
using Application.Handlers.Documents.Helpers;
using Application.Interfaces.Persistence;
using Application.Interfaces.Repositories.Business;
using Application.Interfaces.Services;
using Domain.Entities.Business;
using Domain.Enums;
using Microsoft.Extensions.Logging;
using Microsoft.Graph.Models.ODataErrors;

namespace Infrastructure.Services;

public class SharePointDocumentSyncService(
    ISharePointDocumentClient sharePointClient,
    IDocumentFolderRepository folderRepository,
    ICompanyDocumentRepository documentRepository,
    IDocumentSyncLogRepository syncLogRepository,
    IDateTimeService dateTimeService,
    IUnitOfWork unitOfWork,
    ILogger<SharePointDocumentSyncService> logger) : ISharePointDocumentSyncService
{
    private static readonly TimeSpan StaleSyncTimeout = TimeSpan.FromMinutes(30);

    public async Task<AppResponse<DocumentSyncResultDto>> SyncAsync(
        string triggerSource,
        ulong? triggeredByUserId,
        CancellationToken cancellationToken = default)
    {
        if (!await sharePointClient.IsConfiguredAsync(cancellationToken))
        {
            return AppResponse<DocumentSyncResultDto>.Fail(
                MessageConstants.Document.SharePointNotConfigured,
                statusCode: HttpStatusCode.BadRequest);
        }

        var now = dateTimeService.UtcNow;
        var recoveredCount = await syncLogRepository.MarkStaleRunningSyncsAsFailedAsync(
            now - StaleSyncTimeout,
            now,
            $"Sync timed out or was interrupted before completion (stale > {(int)StaleSyncTimeout.TotalMinutes} minutes).",
            cancellationToken);

        if (recoveredCount > 0)
        {
            logger.LogWarning(
                "Marked {Count} stale SharePoint sync log(s) older than {TimeoutMinutes} minutes as FAILED.",
                recoveredCount,
                (int)StaleSyncTimeout.TotalMinutes);
        }

        if (await syncLogRepository.HasRunningSyncAsync(cancellationToken))
        {
            return AppResponse<DocumentSyncResultDto>.Fail(
                MessageConstants.Document.SharePointSyncRunning,
                statusCode: HttpStatusCode.Conflict);
        }

        var startedAt = dateTimeService.UtcNow;
        var syncLog = new DocumentSyncLog
        {
            TriggerSource = string.IsNullOrWhiteSpace(triggerSource) ? "MANUAL" : triggerSource.Trim().ToUpperInvariant(),
            TriggeredByUserId = triggeredByUserId,
            Status = DocumentSyncStatus.RUNNING,
            StartedAt = startedAt
        };

        syncLogRepository.Add(syncLog);
        await syncLogRepository.SaveChangesAsync(cancellationToken);

        try
        {
            var snapshot = await sharePointClient.FetchLibrarySnapshotAsync(cancellationToken);
            var syncedAt = dateTimeService.UtcNow;

            await unitOfWork.ExecuteInTransactionAsync(async ct =>
            {
                var existingFolders = await folderRepository.GetTrackedSharePointFoldersAsync(ct);
                var existingFolderByExtId = existingFolders
                    .Where(f => !string.IsNullOrWhiteSpace(f.ExternalId))
                    .ToDictionary(f => f.ExternalId!, StringComparer.Ordinal);

                var seenFolderExtIds = new HashSet<string>(StringComparer.Ordinal);
                var resolvedFolderIdByExtId = new Dictionary<string, ulong>(StringComparer.Ordinal);

                // If there are root-level files without a subfolder, create/upsert a dedicated root folder for them.
                var hasRootFiles = snapshot.Files.Any(f => string.IsNullOrWhiteSpace(f.ParentItemId));
                ulong? rootFallbackFolderId = null;
                if (hasRootFiles)
                {
                    var rootExtId = $"root:{snapshot.DriveId}";
                    seenFolderExtIds.Add(rootExtId);
                    if (existingFolderByExtId.TryGetValue(rootExtId, out var existingRoot))
                    {
                        existingRoot.LastSyncedAt = syncedAt;
                        folderRepository.Update(existingRoot);
                        rootFallbackFolderId = existingRoot.Id;
                    }
                    else
                    {
                        var rootCode = await EntityCodeGenerator.GenerateAsync("SharePoint Root", "DOCF", folderRepository.CodeExistsAsync, ct)
                            ?? $"DOCF-SP-{Guid.NewGuid():N}"[..24];

                        var newRoot = new DocumentFolder
                        {
                            ParentId = null,
                            Code = rootCode,
                            Name = "Tài liệu chung",
                            AccessLevel = DocumentAccessLevel.ALL,
                            Source = DocumentSource.SHAREPOINT,
                            ExternalId = rootExtId,
                            LastSyncedAt = syncedAt,
                            IsActive = true
                        };
                        folderRepository.Add(newRoot);
                        await folderRepository.SaveChangesAsync(ct);
                        rootFallbackFolderId = newRoot.Id;
                        syncLog.FoldersCreated++;
                    }
                }

                // Snapshot.Folders is already in BFS parent-before-child order.
                foreach (var spFolder in snapshot.Folders)
                {
                    seenFolderExtIds.Add(spFolder.ItemId);
                    ulong? parentId = null;
                    if (!string.IsNullOrWhiteSpace(spFolder.ParentItemId)
                        && resolvedFolderIdByExtId.TryGetValue(spFolder.ParentItemId, out var resolvedParent))
                    {
                        parentId = resolvedParent;
                    }

                    if (existingFolderByExtId.TryGetValue(spFolder.ItemId, out var existing))
                    {
                        var changed = existing.ParentId != parentId
                            || !string.Equals(existing.Name, Truncate(spFolder.Name, 200), StringComparison.Ordinal)
                            || !string.Equals(existing.ExternalWebUrl, Truncate(spFolder.WebUrl, 1000), StringComparison.Ordinal);

                        existing.ParentId = parentId;
                        existing.Name = Truncate(spFolder.Name, 200)!;
                        existing.ExternalWebUrl = Truncate(spFolder.WebUrl, 1000);
                        existing.LastSyncedAt = syncedAt;
                        folderRepository.Update(existing);

                        resolvedFolderIdByExtId[spFolder.ItemId] = existing.Id;
                        if (changed) syncLog.FoldersUpdated++;
                    }
                    else
                    {
                        var folderName = Truncate(spFolder.Name, 200)!;
                        var code = await EntityCodeGenerator.GenerateAsync(folderName, "DOCF", folderRepository.CodeExistsAsync, ct)
                            ?? $"DOCF-SP-{Guid.NewGuid():N}"[..24];

                        var createdFolder = new DocumentFolder
                        {
                            ParentId = parentId,
                            Code = code,
                            Name = folderName,
                            AccessLevel = DocumentAccessLevel.ALL,
                            Source = DocumentSource.SHAREPOINT,
                            ExternalId = spFolder.ItemId,
                            ExternalWebUrl = Truncate(spFolder.WebUrl, 1000),
                            LastSyncedAt = syncedAt,
                            IsActive = true
                        };

                        folderRepository.Add(createdFolder);
                        await folderRepository.SaveChangesAsync(ct);

                        resolvedFolderIdByExtId[spFolder.ItemId] = createdFolder.Id;
                        syncLog.FoldersCreated++;
                    }
                }

                // Upsert SharePoint files
                var existingDocs = await documentRepository.GetTrackedSharePointDocumentsAsync(ct);
                var existingDocByExtId = existingDocs
                    .Where(d => !string.IsNullOrWhiteSpace(d.ExternalItemId))
                    .ToDictionary(d => d.ExternalItemId!, StringComparer.Ordinal);

                var seenDocExtIds = new HashSet<string>(StringComparer.Ordinal);
                foreach (var spFile in snapshot.Files)
                {
                    ulong folderId;
                    if (!string.IsNullOrWhiteSpace(spFile.ParentItemId)
                        && resolvedFolderIdByExtId.TryGetValue(spFile.ParentItemId, out var mappedFolderId))
                    {
                        folderId = mappedFolderId;
                    }
                    else if (rootFallbackFolderId.HasValue)
                    {
                        folderId = rootFallbackFolderId.Value;
                    }
                    else
                    {
                        continue;
                    }

                    seenDocExtIds.Add(spFile.ItemId);
                    var safeFileName = Truncate(spFile.Name, 255)!;
                    var fileType = DocumentFileValidation.GetFileType(safeFileName);
                    var defaultTitle = Truncate(Path.GetFileNameWithoutExtension(safeFileName), 250);
                    if (string.IsNullOrWhiteSpace(defaultTitle))
                        defaultTitle = Truncate(safeFileName, 250)!;

                    if (existingDocByExtId.TryGetValue(spFile.ItemId, out var existingDoc))
                    {
                        var isUnchanged = !string.IsNullOrWhiteSpace(spFile.ETag)
                            && string.Equals(existingDoc.ExternalETag, spFile.ETag, StringComparison.Ordinal)
                            && existingDoc.FolderId == folderId
                            && string.Equals(existingDoc.FileName, safeFileName, StringComparison.Ordinal);

                        if (isUnchanged)
                        {
                            existingDoc.LastSyncedAt = syncedAt;
                            documentRepository.Update(existingDoc);
                            syncLog.DocumentsSkipped++;
                            continue;
                        }

                        var oldDefaultTitle = Path.GetFileNameWithoutExtension(existingDoc.FileName);
                        if (string.Equals(existingDoc.Title, oldDefaultTitle, StringComparison.Ordinal))
                            existingDoc.Title = defaultTitle;

                        existingDoc.FolderId = folderId;
                        existingDoc.FileName = safeFileName;
                        existingDoc.FileType = fileType;
                        existingDoc.ContentType = Truncate(spFile.ContentType, 255);
                        existingDoc.FileSize = Math.Max(0L, spFile.Size);
                        existingDoc.ExternalDriveId = spFile.DriveId;
                        existingDoc.ExternalETag = Truncate(spFile.ETag, 200);
                        existingDoc.ExternalWebUrl = Truncate(spFile.WebUrl, 1000);
                        existingDoc.ExternalLastModifiedAt = spFile.LastModifiedUtc;
                        existingDoc.LastSyncedAt = syncedAt;
                        documentRepository.Update(existingDoc);
                        syncLog.DocumentsUpdated++;
                    }
                    else
                    {
                        var newDoc = new CompanyDocument
                        {
                            FolderId = folderId,
                            Title = defaultTitle,
                            Source = DocumentSource.SHAREPOINT,
                            FileAttachmentId = null,
                            FileName = safeFileName,
                            FileType = fileType,
                            ContentType = Truncate(spFile.ContentType, 255),
                            FileSize = Math.Max(0L, spFile.Size),
                            AccessLevel = DocumentAccessLevel.ALL,
                            AllowAiRead = true,
                            ExternalDriveId = spFile.DriveId,
                            ExternalItemId = spFile.ItemId,
                            ExternalETag = Truncate(spFile.ETag, 200),
                            ExternalWebUrl = Truncate(spFile.WebUrl, 1000),
                            ExternalLastModifiedAt = spFile.LastModifiedUtc,
                            LastSyncedAt = syncedAt,
                            IsActive = true
                        };

                        documentRepository.Add(newDoc);
                        syncLog.DocumentsCreated++;
                    }
                }

                // Soft-delete SharePoint documents removed from SharePoint
                foreach (var staleDoc in existingDocs.Where(d => !seenDocExtIds.Contains(d.ExternalItemId!)))
                {
                    documentRepository.Remove(staleDoc);
                    syncLog.DocumentsDeleted++;
                }

                await documentRepository.SaveChangesAsync(ct);

                // Soft-delete SharePoint folders removed from SharePoint (deepest first; skip if manual items still inside)
                var staleFolders = existingFolders
                    .Where(f => !seenFolderExtIds.Contains(f.ExternalId!))
                    .OrderByDescending(f => f.ParentId.HasValue)
                    .ToList();

                foreach (var staleFolder in staleFolders)
                {
                    var hasDocs = await documentRepository.AnyAsync(d => d.FolderId == staleFolder.Id, ct);
                    var hasChildren = await folderRepository.AnyAsync(c => c.ParentId == staleFolder.Id, ct);
                    if (!hasDocs && !hasChildren)
                    {
                        folderRepository.Remove(staleFolder);
                        syncLog.FoldersDeleted++;
                    }
                }

                await folderRepository.SaveChangesAsync(ct);
            }, cancellationToken: cancellationToken);

            syncLog.Status = DocumentSyncStatus.SUCCESS;
            syncLog.CompletedAt = dateTimeService.UtcNow;
            syncLogRepository.Update(syncLog);
            await syncLogRepository.SaveChangesAsync(cancellationToken);

            return AppResponse<DocumentSyncResultDto>.Success(ToResult(syncLog), MessageConstants.MessageResponse.Success);
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "SharePoint document sync failed.");
            var errorMessage = ex is ODataError odata && !string.IsNullOrWhiteSpace(odata.Error?.Message)
                ? $"{odata.Error.Code ?? "ODataError"}: {odata.Error.Message}"
                : ex.Message;

            syncLog.Status = DocumentSyncStatus.FAILED;
            syncLog.ErrorMessage = Truncate(errorMessage, 2000);
            syncLog.CompletedAt = dateTimeService.UtcNow;
            syncLogRepository.Update(syncLog);
            await syncLogRepository.SaveChangesAsync(CancellationToken.None);

            return AppResponse<DocumentSyncResultDto>.Fail(
                MessageConstants.Document.SharePointSyncFailed,
                statusCode: HttpStatusCode.BadGateway);
        }
    }

    private static DocumentSyncResultDto ToResult(DocumentSyncLog log) => new()
    {
        SyncLogId = log.Id,
        Status = log.Status.ToString(),
        FoldersCreated = log.FoldersCreated,
        FoldersUpdated = log.FoldersUpdated,
        FoldersDeleted = log.FoldersDeleted,
        DocumentsCreated = log.DocumentsCreated,
        DocumentsUpdated = log.DocumentsUpdated,
        DocumentsSkipped = log.DocumentsSkipped,
        DocumentsDeleted = log.DocumentsDeleted,
        ErrorMessage = log.ErrorMessage,
        StartedAt = log.StartedAt,
        CompletedAt = log.CompletedAt
    };

    private static string? Truncate(string? value, int maxLength)
    {
        if (string.IsNullOrWhiteSpace(value)) return null;
        var trimmed = value.Trim();
        return trimmed.Length <= maxLength ? trimmed : trimmed[..maxLength];
    }
}
