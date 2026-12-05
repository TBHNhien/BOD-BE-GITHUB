using Domain.Entities.Base;
using Domain.Enums;

namespace Domain.Entities.Business;

public class HrSyncLog : BaseEntity
{
    public string ExternalSource { get; set; } = string.Empty;
    public HrSyncType SyncType { get; set; }
    public string TriggerSource { get; set; } = string.Empty;
    public ulong? TriggeredByUserId { get; set; }
    public HrSyncStatus Status { get; set; }
    public DateTime? CursorUsedUtc { get; set; }
    public DateTime? NextCursorUtc { get; set; }
    public int DepartmentsUpserted { get; set; }
    public int DepartmentsDeactivated { get; set; }
    public int EmployeesUpserted { get; set; }
    public DateTime StartedAt { get; set; }
    public DateTime? CompletedAt { get; set; }
    public string? ErrorMessage { get; set; }
}
