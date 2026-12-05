using Domain.Entities.Base;

namespace Domain.Entities.Business;

public class HrDepartment : ModificationAuditedEntity
{
    public string ExternalSource { get; set; } = string.Empty;
    public string ExternalId { get; set; } = string.Empty;
    public string Code { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;
    public string? ParentExternalId { get; set; }
    public string? ManagerExternalEmployeeId { get; set; }
    public bool IsActive { get; set; } = true;
    public DateTime SourceUpdatedAt { get; set; }
    public DateTime LastSyncedAt { get; set; }

    public IList<HrEmployee> Employees { get; set; } = [];
}
