namespace Application.Handlers.AuditLogs.DTOs;

public class AuditLogFieldChangeDto
{
    public string? FieldName { get; set; }
    public string? OldValue { get; set; }
    public string? NewValue { get; set; }
}

public class AuditLogChangeSetResponse
{
    public Guid ChangeSetId { get; set; }
    public string Action { get; set; } = string.Empty;
    public string EntityTable { get; set; } = string.Empty;
    public string EntityId { get; set; } = string.Empty;
    public DateTime? CreatedAt { get; set; }
    public ulong? CreatorId { get; set; }
    public string? CreatorName { get; set; }
    public string? CreatorEmail { get; set; }
    public string? IpAddress { get; set; }
    public string? UserAgent { get; set; }
    public List<AuditLogFieldChangeDto> ModifiedFields { get; set; } = [];
}

public class AuditLogEntityChangeDto
{
    public string Action { get; set; } = string.Empty;
    public string EntityTable { get; set; } = string.Empty;
    public string EntityId { get; set; } = string.Empty;
    public List<AuditLogFieldChangeDto> ModifiedFields { get; set; } = [];
}

public class AuditLogChangeSetDetailResponse
{
    public Guid ChangeSetId { get; set; }
    public DateTime? CreatedAt { get; set; }
    public ulong? CreatorId { get; set; }
    public string? CreatorName { get; set; }
    public string? CreatorEmail { get; set; }
    public string? IpAddress { get; set; }
    public string? UserAgent { get; set; }
    public List<AuditLogEntityChangeDto> Changes { get; set; } = [];
}

public class AuditLogFilterOptionsResponse
{
    public IReadOnlyList<string> Actions { get; set; } = [];
    public IReadOnlyList<string> Categories { get; set; } = [];
    public IReadOnlyList<string> EntityTables { get; set; } = [];
}

public class AuditLogFilterRequest
{
    public string? Search { get; init; }
    public string? Category { get; init; }
    public string[]? Actions { get; init; }
    public string[]? EntityTables { get; init; }
    public string? EntityId { get; init; }
    public string? FieldName { get; init; }
    public ulong? CreatorId { get; init; }
    public Guid? ChangeSetId { get; init; }
    public string? IpAddress { get; init; }
    public DateTime? FromDate { get; init; }
    public DateTime? ToDate { get; init; }
    public bool SortAscending { get; init; }
    public int Page { get; init; } = 1;
    public int PageSize { get; init; } = 10;
}
