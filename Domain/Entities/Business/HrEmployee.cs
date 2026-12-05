using Domain.Entities.Base;
using Domain.Enums;

namespace Domain.Entities.Business;

public class HrEmployee : ModificationAuditedEntity
{
    public string ExternalSource { get; set; } = string.Empty;
    public string ExternalId { get; set; } = string.Empty;
    public string EmployeeCode { get; set; } = string.Empty;
    public string FullName { get; set; } = string.Empty;
    public string? Email { get; set; }
    public string? Phone { get; set; }
    public ulong? DepartmentId { get; set; }
    public string? DepartmentExternalId { get; set; }
    public string? DepartmentCode { get; set; }
    public string? DepartmentName { get; set; }
    public string? ManagerExternalEmployeeId { get; set; }
    public string? JobTitle { get; set; }
    public HrEmployeeStatus Status { get; set; } = HrEmployeeStatus.ACTIVE;
    public DateOnly JoinDate { get; set; }
    public DateOnly? ResignDate { get; set; }
    public bool IsDeletedAtSource { get; set; }
    public DateTime SourceUpdatedAt { get; set; }
    public DateTime LastSyncedAt { get; set; }

    public HrDepartment? Department { get; set; }
}
