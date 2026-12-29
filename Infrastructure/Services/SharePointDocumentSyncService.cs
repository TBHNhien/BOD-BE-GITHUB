using System.Net;
using Application.Common.Constants;
using Application.Common.Helpers;
using Application.Common.Localization;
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
    private static readonly TimeSpan StaleSyncTimeout = TimeSpan.FromMinutes(10);
    private static readonly object ActiveSyncGate = new();
    private static CancellationTokenSource? _activeSyncCts;
    private static bool _cancelledByUser;

    public async Task<int> RecoverOrphanedRunningSyncsAsync(
        CancellationToken cancellationToken = default)
    {
        lock (ActiveSyncGate)
        {
            if (_activeSyncCts != null)
                return 0;
        }

        var now = dateTimeService.UtcNow;
        var recoveredCount = await syncLogRepository.MarkAllRunningSyncsAsFailedAsync(
            now,
            "Sync was interrupted because the server restarted.",
            cancellationToken);

        if (recoveredCount > 0)
        {
            logger.LogWarning(
                "Recovered {Count} orphaned RUNNING SharePoint sync log(s) on server startup.",
                recoveredCount);
        }

        return recoveredCount;
    }

    public async Task<AppResponse> CancelRunningSyncAsync(
        ulong? cancelledByUserId,
        CancellationToken cancellationToken = default)
    {
        var signalledInProcess = false;
        lock (ActiveSyncGate)
        {
            if (_activeSyncCts != null && !_activeSyncCts.IsCancellationRequested)
            {
                _cancelledByUser = true;
                _activeSyncCts.Cancel();
                signalledInProcess = true;
            }
        }

        var now = dateTimeService.UtcNow;
        var reason = cancelledByUserId.HasValue
            ? $"Sync was cancelled by user #{cancelledByUserId.Value}."
            : "Sync was cancelled by user.";

        var updatedCount = await syncLogRepository.MarkAllRunningSyncsAsFailedAsync(
            now,
            reason,
            cancellationToken);

        if (!signalledInProcess && updatedCount == 0)
        {
            return AppResponse.Fail(
                L.Get("SharePoint_NoRunningSync"),
                statusCode: HttpStatusCode.NotFound);
        }

        logger.LogWarning(
            "SharePoint document sync cancelled by user {UserId} (signalledInProcess={Signalled}, logsMarkedFailed={Count}).",
            cancelledByUserId,
            signalledInProcess,
            updatedCount);

        return AppResponse.Success(MessageConstants.MessageResponse.Success);
    }

    public async Task<AppResponse<DocumentSyncResultDto>> SyncAsync(
        string triggerSource,
        ulong? triggeredByUserId,
        CancellationToken cancellationToken = default)
    {
        if (!await sharePointClient.IsUserEnabledAsync(cancellationToken))
        {
            return AppResponse<DocumentSyncResultDto>.Fail(
                L.Get("SharePoint_SyncDisabled"),
                statusCode: HttpStatusCode.BadRequest);
        }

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

        using var linkedCts = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        linkedCts.CancelAfter(StaleSyncTimeout);
        lock (ActiveSyncGate)
        {
            _activeSyncCts = linkedCts;
            _cancelledByUser = false;
        }

        try
        {
            var syncToken = linkedCts.Token;
            var snapshot = await sharePointClient.FetchLibrarySnapshotAsync(syncToken);
            var syncedAt = dateTimeService.UtcNow;
            syncLog.DocumentsSkipped += snapshot.SkippedUnsupportedFiles;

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
                var staleDocs = existingDocs
                    .Where(d => !seenDocExtIds.Contains(d.ExternalItemId!))
                    .ToList();

                foreach (var staleDoc in staleDocs)
                {
                    documentRepository.Remove(staleDoc);
                    syncLog.DocumentsDeleted++;
                }

                await documentRepository.SaveChangesAsync(ct);

                // Detach soft-deleted documents so EF Core does not treat them as active dependents
                // when soft-deleting their parent SharePoint folders with DeleteBehavior.Restrict.
                documentRepository.DetachRange(staleDocs);

                // Soft-delete SharePoint folders removed from SharePoint (deepest first; skip if manual items still inside)
                var existingFolderById = existingFolders.ToDictionary(f => f.Id);
                var staleFolders = existingFolders
                    .Where(f => !seenFolderExtIds.Contains(f.ExternalId!))
                    .OrderByDescending(f => GetFolderDepth(f, existingFolderById))
                    .ToList();

                foreach (var staleFolder in staleFolders)
                {
                    var hasDocs = await documentRepository.AnyAsync(d => d.FolderId == staleFolder.Id, ct);
                    var hasChildren = await folderRepository.AnyAsync(c => c.ParentId == staleFolder.Id, ct);

                    if (!hasDocs && !hasChildren)
                    {
                        folderRepository.Remove(staleFolder);
                        await folderRepository.SaveChangesAsync(ct);
                        folderRepository.Detach(staleFolder);
                        syncLog.FoldersDeleted++;
                    }
                }
            }, cancellationToken: syncToken);

            syncToken.ThrowIfCancellationRequested();

            syncLog.Status = DocumentSyncStatus.SUCCESS;
            syncLog.CompletedAt = dateTimeService.UtcNow;
            syncLogRepository.Update(syncLog);
            await syncLogRepository.SaveChangesAsync(syncToken);

            return AppResponse<DocumentSyncResultDto>.Success(ToResult(syncLog), MessageConstants.MessageResponse.Success);
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "SharePoint document sync failed.");
            bool cancelledByUser;
            lock (ActiveSyncGate)
            {
                cancelledByUser = _cancelledByUser;
            }

            var errorMessage = ex is ODataError odata && !string.IsNullOrWhiteSpace(odata.Error?.Message)
                ? $"{odata.Error.Code ?? "ODataError"}: {odata.Error.Message}"
                : ex is OperationCanceledException && linkedCts.IsCancellationRequested && !cancellationToken.IsCancellationRequested
                    ? (cancelledByUser
                        ? "Sync was cancelled by user."
                        : $"Sync timed out after {(int)StaleSyncTimeout.TotalMinutes} minutes.")
                    : ex.Message;

            var failedAt = dateTimeService.UtcNow;
            var truncatedError = Truncate(errorMessage, 2000);
            syncLog.Status = DocumentSyncStatus.FAILED;
            syncLog.ErrorMessage = truncatedError;
            syncLog.CompletedAt = failedAt;
            await syncLogRepository.MarkAsFailedAsync(syncLog.Id, failedAt, truncatedError, CancellationToken.None);

            return AppResponse<DocumentSyncResultDto>.Fail(
                MessageConstants.Document.SharePointSyncFailed,
                statusCode: HttpStatusCode.BadGateway);
        }
        finally
        {
            lock (ActiveSyncGate)
            {
                if (ReferenceEquals(_activeSyncCts, linkedCts))
                {
                    _activeSyncCts = null;
                    _cancelledByUser = false;
                }
            }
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

    private static int GetFolderDepth(DocumentFolder folder, Dictionary<ulong, DocumentFolder> folderById)
    {
        var depth = 0;
        var visited = new HashSet<ulong> { folder.Id };
        var currentParentId = folder.ParentId;
        while (currentParentId.HasValue
            && visited.Add(currentParentId.Value)
            && folderById.TryGetValue(currentParentId.Value, out var parent))
        {
            depth++;
            currentParentId = parent.ParentId;
        }
        return depth;
    }

    private static string? Truncate(string? value, int maxLength)
    {
        if (string.IsNullOrWhiteSpace(value)) return null;
        var trimmed = value.Trim();
        return trimmed.Length <= maxLength ? trimmed : trimmed[..maxLength];
    }
}
