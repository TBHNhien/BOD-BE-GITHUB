using Domain.Entities.Base;

namespace Domain.Entities.Business;

public class SaasCategory : DeletionAuditedEntity
{
    public string Code { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;
    public string? Description { get; set; }
    public int SortOrder { get; set; }
    public bool IsActive { get; set; } = true;

    public IList<SaasSubscription> Subscriptions { get; set; } = [];
}
