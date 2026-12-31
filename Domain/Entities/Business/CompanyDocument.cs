using Domain.Entities.Base;
using Domain.Entities.System;
using Domain.Enums;

namespace Domain.Entities.Business;

public class CompanyDocument : DeletionAuditedEntity
{
    public ulong FolderId { get; set; }
    public string Title { get; set; } = string.Empty;
    public string? Summary { get; set; }
    public DocumentSource Source { get; set; } = DocumentSource.MANUAL;
    public ulong? FileAttachmentId { get; set; }
    public string FileName { get; set; } = string.Empty;
    public string FileType { get; set; } = string.Empty;
    public string? ContentType { get; set; }
    public long FileSize { get; set; }
    public DocumentAccessLevel AccessLevel { get; set; } = DocumentAccessLevel.ALL;
    public DocumentLanguage Language { get; set; } = DocumentLanguage.NONE;
    public bool AllowAiRead { get; set; } = true;
    public string? ExternalDriveId { get; set; }
    public string? ExternalItemId { get; set; }
    public string? ExternalETag { get; set; }
    public string? ExternalWebUrl { get; set; }
    public DateTime? ExternalLastModifiedAt { get; set; }
    public DateTime? LastSyncedAt { get; set; }
    public int SortOrder { get; set; }
    public bool IsActive { get; set; } = true;

    /// <summary>What the AI knowledge index last sent to ContextHub: the access-level source and a hash of the content.</summary>
    public string? AiIndexedVersion { get; set; }
    /// <summary>The document's id in ContextHub; null while its content cannot be searched.</summary>
    public string? AiIndexDocumentId { get; set; }
    /// <summary>The ContextHub job still indexing the last upload.</summary>
    public string? AiIndexJobId { get; set; }

    public DocumentFolder Folder { get; set; } = null!;
    public FileAttachment? FileAttachment { get; set; }
}
