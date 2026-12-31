using Application.Common.Extensions;
using Domain.Entities.Business;
using Domain.Enums;

namespace Application.Handlers.DocumentFolders.DTOs;

public class DocumentFolderResponse
{
    public ulong Id { get; set; }
    public ulong? ParentId { get; set; }
    public string? ParentName { get; set; }
    public string Code { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;
    public string? Description { get; set; }
    public string? Icon { get; set; }
    public DocumentSource Source { get; set; }
    public DocumentAccessLevel AccessLevel { get; set; }
    public string AccessLevelLabel { get; set; } = string.Empty;
    public DocumentAccessLevel EffectiveAccessLevel { get; set; }
    public DocumentLanguage Language { get; set; }
    public DocumentLanguage EffectiveLanguage { get; set; }
    public string? ExternalWebUrl { get; set; }
    public DateTime? LastSyncedAt { get; set; }
    public int SortOrder { get; set; }
    public bool IsActive { get; set; }
    public int DirectDocumentCount { get; set; }
    public int TotalDocumentCount { get; set; }
    public DateTime? CreatedAt { get; set; }
    public DateTime? UpdatedAt { get; set; }

    public static DocumentFolderResponse FromEntity(
        DocumentFolder folder,
        string? parentName,
        DocumentAccessLevel effectiveLevel,
        DocumentLanguage inheritedLanguage,
        int directCount = 0,
        int totalCount = 0) => new()
    {
        Id = folder.Id,
        ParentId = folder.ParentId,
        ParentName = parentName,
        Code = folder.Code,
        Name = folder.Name,
        Description = folder.Description,
        Icon = folder.Icon,
        Source = folder.Source,
        AccessLevel = folder.AccessLevel,
        AccessLevelLabel = folder.AccessLevel.GetLocalizedDisplayLabel(),
        EffectiveAccessLevel = effectiveLevel,
        Language = folder.Language,
        EffectiveLanguage = folder.Language != DocumentLanguage.NONE ? folder.Language : inheritedLanguage,
        ExternalWebUrl = folder.ExternalWebUrl,
        LastSyncedAt = folder.LastSyncedAt,
        SortOrder = folder.SortOrder,
        IsActive = folder.IsActive,
        DirectDocumentCount = directCount,
        TotalDocumentCount = totalCount,
        CreatedAt = folder.CreatedAt,
        UpdatedAt = folder.LastModifiedAt ?? folder.CreatedAt
    };
}

public class DocumentFolderTreeNodeResponse : DocumentFolderResponse
{
    public List<DocumentFolderTreeNodeResponse> Children { get; set; } = [];
}
