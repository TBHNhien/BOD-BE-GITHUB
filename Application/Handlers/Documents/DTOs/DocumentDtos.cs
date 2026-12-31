using Application.Common.Extensions;
using Domain.Entities.Business;
using Domain.Enums;

namespace Application.Handlers.Documents.DTOs;

public class DocumentResponse
{
    public ulong Id { get; set; }
    public ulong FolderId { get; set; }
    public string FolderCode { get; set; } = string.Empty;
    public string FolderName { get; set; } = string.Empty;
    public string Title { get; set; } = string.Empty;
    public string? Summary { get; set; }
    public DocumentSource Source { get; set; }
    public ulong? FileAttachmentId { get; set; }
    public string FileName { get; set; } = string.Empty;
    public string FileType { get; set; } = string.Empty;
    public string? ContentType { get; set; }
    public long FileSize { get; set; }
    public DocumentAccessLevel AccessLevel { get; set; }
    public string AccessLevelLabel { get; set; } = string.Empty;
    public DocumentAccessLevel EffectiveAccessLevel { get; set; }
    public DocumentLanguage Language { get; set; }
    public DocumentLanguage EffectiveLanguage { get; set; }
    public bool AllowAiRead { get; set; }
    public string? ExternalWebUrl { get; set; }
    public DateTime? ExternalLastModifiedAt { get; set; }
    public DateTime? LastSyncedAt { get; set; }
    public int SortOrder { get; set; }
    public bool IsActive { get; set; }
    public DateTime? CreatedAt { get; set; }
    public DateTime? UpdatedAt { get; set; }

    public static DocumentResponse FromEntity(
        CompanyDocument document,
        DocumentAccessLevel effectiveFolderLevel,
        DocumentLanguage folderLanguage,
        DocumentFolder? folder = null)
    {
        var resolvedFolder = folder ?? document.Folder;
        var effectiveLevel = (int)effectiveFolderLevel > (int)document.AccessLevel
            ? effectiveFolderLevel
            : document.AccessLevel;

        return new DocumentResponse
        {
            Id = document.Id,
            FolderId = document.FolderId,
            FolderCode = resolvedFolder?.Code ?? string.Empty,
            FolderName = resolvedFolder?.Name ?? string.Empty,
            Title = document.Title,
            Summary = document.Summary,
            Source = document.Source,
            FileAttachmentId = document.FileAttachmentId,
            FileName = !string.IsNullOrWhiteSpace(document.FileName)
                ? document.FileName
                : (document.FileAttachment?.FileName ?? string.Empty),
            FileType = document.FileType,
            ContentType = document.ContentType ?? document.FileAttachment?.ContentType,
            FileSize = document.FileSize > 0 ? document.FileSize : (document.FileAttachment?.Size ?? 0),
            AccessLevel = document.AccessLevel,
            AccessLevelLabel = document.AccessLevel.GetLocalizedDisplayLabel(),
            EffectiveAccessLevel = effectiveLevel,
            Language = document.Language,
            EffectiveLanguage = document.Language != DocumentLanguage.NONE ? document.Language : folderLanguage,
            AllowAiRead = document.AllowAiRead,
            ExternalWebUrl = document.ExternalWebUrl,
            ExternalLastModifiedAt = document.ExternalLastModifiedAt,
            LastSyncedAt = document.LastSyncedAt,
            SortOrder = document.SortOrder,
            IsActive = document.IsActive,
            CreatedAt = document.CreatedAt,
            UpdatedAt = document.ExternalLastModifiedAt ?? document.LastModifiedAt ?? document.CreatedAt
        };
    }
}

public class DocumentFileDownloadResult
{
    public Stream Stream { get; set; } = Stream.Null;
    public string FileName { get; set; } = string.Empty;
    public string ContentType { get; set; } = "application/octet-stream";
    public long Size { get; set; }
}

public class DocumentPreviewResponse
{
    public string Mode { get; set; } = "FILE_STREAM";
    public string? PreviewUrl { get; set; }
    public string FallbackFileUrl { get; set; } = string.Empty;
    public string FileName { get; set; } = string.Empty;
    public string ContentType { get; set; } = "application/octet-stream";
    public long Size { get; set; }
}

public class DocumentDownloadUrlResponse
{
    public string Mode { get; set; } = "FILE_STREAM";
    public string? DownloadUrl { get; set; }
    public string FallbackFileUrl { get; set; } = string.Empty;
    public string FileName { get; set; } = string.Empty;
    public string ContentType { get; set; } = "application/octet-stream";
    public long Size { get; set; }
}

public class DocumentSyncResultDto
{
    public ulong SyncLogId { get; set; }
    public string Status { get; set; } = string.Empty;
    public int FoldersCreated { get; set; }
    public int FoldersUpdated { get; set; }
    public int FoldersDeleted { get; set; }
    public int DocumentsCreated { get; set; }
    public int DocumentsUpdated { get; set; }
    public int DocumentsSkipped { get; set; }
    public int DocumentsDeleted { get; set; }
    public string? ErrorMessage { get; set; }
    public DateTime StartedAt { get; set; }
    public DateTime? CompletedAt { get; set; }
}

public class DocumentSyncLogResponse
{
    public ulong Id { get; set; }
    public string TriggerSource { get; set; } = string.Empty;
    public ulong? TriggeredByUserId { get; set; }
    public string Status { get; set; } = string.Empty;
    public int FoldersCreated { get; set; }
    public int FoldersUpdated { get; set; }
    public int FoldersDeleted { get; set; }
    public int DocumentsCreated { get; set; }
    public int DocumentsUpdated { get; set; }
    public int DocumentsSkipped { get; set; }
    public int DocumentsDeleted { get; set; }
    public string? ErrorMessage { get; set; }
    public DateTime StartedAt { get; set; }
    public DateTime? CompletedAt { get; set; }

    public static DocumentSyncLogResponse FromEntity(DocumentSyncLog log) => new()
    {
        Id = log.Id,
        TriggerSource = log.TriggerSource,
        TriggeredByUserId = log.TriggeredByUserId,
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
}

public class SharePointConfigResponse
{
    public bool Enabled { get; set; }
    public bool ServerEnabled { get; set; }
    public bool UserEnabled { get; set; } = true;
    public bool IsConfigured { get; set; }
    public string Source { get; set; } = "NONE";
    public string? SharePointUrl { get; set; }
    public string? SiteHostname { get; set; }
    public string? SitePath { get; set; }
    public string? DriveName { get; set; }
    public string? RootFolderPath { get; set; }
    public string CronExpression { get; set; } = string.Empty;
    public string TimeZoneId { get; set; } = string.Empty;
    public bool WebhookEnabled { get; set; }
    public DateTime? UpdatedAt { get; set; }
    public ulong? UpdatedByUserId { get; set; }
    public DocumentSyncResultDto? SyncResult { get; set; }
    /// <summary>Lý do đồng bộ không chạy khi SyncImmediately = true (đang có lượt khác chạy, chưa cấu hình đủ…).</summary>
    public string? SyncSkippedReason { get; set; }
}

public class InitDocumentUploadResponse
{
    public string StorageKey { get; set; } = string.Empty;
    public string UploadUrl { get; set; } = string.Empty;
    public DateTime ExpiresAtUtc { get; set; }
    public Dictionary<string, string> RequiredHeaders { get; set; } = [];
    public long MaxFileSizeBytes { get; set; }
}
