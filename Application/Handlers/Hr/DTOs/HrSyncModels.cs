using Domain.Enums;

namespace Application.Handlers.Hr.DTOs;

public class HrExternalEnvelope<T>
{
    public bool Result { get; set; }
    public int StatusCode { get; set; }
    public string? Message { get; set; }
    public T? Data { get; set; }
}

public class HrExternalDepartmentListData
{
    public List<HrExternalDepartmentItem> Items { get; set; } = [];
}

public class HrExternalDepartmentItem
{
    public string Id { get; set; } = string.Empty;
    public string Code { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;
    public string? ParentId { get; set; }
    public string? ManagerEmployeeId { get; set; }
    public bool IsActive { get; set; } = true;
    public DateTime UpdatedAt { get; set; }
}

public class HrExternalEmployeePageData
{
    public int Page { get; set; }
    public int PageSize { get; set; }
    public int Total { get; set; }
    public int TotalPages { get; set; }
    public List<HrExternalEmployeeItem> Items { get; set; } = [];
}

public class HrExternalEmployeeItem
{
    public string Id { get; set; } = string.Empty;
    public string EmployeeCode { get; set; } = string.Empty;
    public string FullName { get; set; } = string.Empty;
    public string? Email { get; set; }
    public string? Phone { get; set; }
    public string? DepartmentId { get; set; }
    public string? DepartmentCode { get; set; }
    public string? DepartmentName { get; set; }
    public string? ManagerEmployeeId { get; set; }
    public string? JobTitle { get; set; }
    public string Status { get; set; } = nameof(HrEmployeeStatus.ACTIVE);
    public DateOnly JoinDate { get; set; }
    public DateOnly? ResignDate { get; set; }
    public bool IsDeleted { get; set; }
    public DateTime UpdatedAt { get; set; }
}

public class HrSyncResultDto
{
    public ulong? SyncLogId { get; set; }
    public string ExternalSource { get; set; } = string.Empty;
    public string SyncType { get; set; } = string.Empty;
    public string TriggerSource { get; set; } = string.Empty;
    public string Status { get; set; } = string.Empty;
    public DateTime? CursorUsedUtc { get; set; }
    public DateTime? NextCursorUtc { get; set; }
    public int DepartmentsUpserted { get; set; }
    public int DepartmentsDeactivated { get; set; }
    public int EmployeesUpserted { get; set; }
    public DateTime StartedAt { get; set; }
    public DateTime? CompletedAt { get; set; }
    public string? ErrorMessage { get; set; }
}

public class HrSyncLogResponse
{
    public ulong Id { get; set; }
    public string ExternalSource { get; set; } = string.Empty;
    public string SyncType { get; set; } = string.Empty;
    public string TriggerSource { get; set; } = string.Empty;
    public ulong? TriggeredByUserId { get; set; }
    public string Status { get; set; } = string.Empty;
    public DateTime? CursorUsedUtc { get; set; }
    public DateTime? NextCursorUtc { get; set; }
    public int DepartmentsUpserted { get; set; }
    public int DepartmentsDeactivated { get; set; }
    public int EmployeesUpserted { get; set; }
    public DateTime StartedAt { get; set; }
    public DateTime? CompletedAt { get; set; }
    public string? ErrorMessage { get; set; }
}
