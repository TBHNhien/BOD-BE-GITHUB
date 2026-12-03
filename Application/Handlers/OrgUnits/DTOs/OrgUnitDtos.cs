namespace Application.Handlers.OrgUnits.DTOs;

public class OrgUnitResponse
{
    public ulong Id { get; set; }
    public string Code { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;
    public string? NameEn { get; set; }
    public ulong? ParentId { get; set; }
    public string? ParentCode { get; set; }
    public string? ParentName { get; set; }
    public int Headcount { get; set; }
    public int DisplayOrder { get; set; }
    public bool IsActive { get; set; }
    public DateTime? CreatedAt { get; set; }
    public DateTime? UpdatedAt { get; set; }
}

public class OrgUnitCreatedResponse
{
    public ulong Id { get; set; }
    public string Code { get; set; } = string.Empty;
}

public class OrgChartNodeDto
{
    public ulong Id { get; set; }
    public string Code { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;
    public string? NameEn { get; set; }
    public int Level { get; set; }
    public ulong? ParentId { get; set; }
    public int Headcount { get; set; }
    public int SubtreeHeadcount { get; set; }
    public int DisplayOrder { get; set; }
    public bool IsActive { get; set; }
    public List<OrgChartNodeDto> Children { get; set; } = [];
}
