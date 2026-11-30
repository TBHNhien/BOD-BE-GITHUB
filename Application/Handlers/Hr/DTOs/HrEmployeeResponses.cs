namespace Application.Handlers.Hr.DTOs;

public class HrDepartmentResponse
{
    public ulong Id { get; set; }
    public string ExternalId { get; set; } = string.Empty;
    public string Code { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;
    public string? ParentExternalId { get; set; }
    public string? ManagerExternalEmployeeId { get; set; }
    public bool IsActive { get; set; }
    public int ActiveEmployeeCount { get; set; }
    public DateTime SourceUpdatedAt { get; set; }
    public DateTime LastSyncedAt { get; set; }
}

public class HrEmployeeResponse
{
    public ulong Id { get; set; }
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
    public string Status { get; set; } = string.Empty;
    public DateOnly JoinDate { get; set; }
    public DateOnly? ResignDate { get; set; }
    public DateTime SourceUpdatedAt { get; set; }
    public DateTime LastSyncedAt { get; set; }
}
