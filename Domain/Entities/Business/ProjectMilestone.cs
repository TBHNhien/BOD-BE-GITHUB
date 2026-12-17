using Domain.Entities.Base;
using Domain.Enums;

namespace Domain.Entities.Business;

public class ProjectMilestone : ModificationAuditedEntity
{
    public ulong ProjectId { get; set; }
    public ProjectMilestoneType Type { get; set; }
    public DateOnly? PlannedDate { get; set; }
    public DateOnly? ActualDate { get; set; }
    public int? Status { get; set; }
}
