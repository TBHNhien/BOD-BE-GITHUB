using Domain.Entities.Base;
using Domain.Enums;

namespace Domain.Entities.Business;

public class DocumentFolder : DeletionAuditedEntity
{
    public ulong? ParentId { get; set; }
    public string Code { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;
    public string? Description { get; set; }
    public string? Icon { get; set; }
    public DocumentAccessLevel AccessLevel { get; set; } = DocumentAccessLevel.ALL;
    public DocumentLanguage Language { get; set; } = DocumentLanguage.NONE;
    public DocumentSource Source { get; set; } = DocumentSource.MANUAL;
    public string? ExternalId { get; set; }
    public string? ExternalWebUrl { get; set; }
    public DateTime? LastSyncedAt { get; set; }
    public int SortOrder { get; set; }
    public bool IsActive { get; set; } = true;

    public DocumentFolder? Parent { get; set; }
    public IList<DocumentFolder> Children { get; set; } = [];
    public IList<CompanyDocument> Documents { get; set; } = [];
}
