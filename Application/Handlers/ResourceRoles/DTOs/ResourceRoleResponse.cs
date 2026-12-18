using Domain.Entities.Business;

namespace Application.Handlers.ResourceRoles.DTOs;

public class ResourceRoleResponse
{
    public ulong Id { get; set; }
    public string Code { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;
    public decimal DefaultUnitCost { get; set; }
    public string Currency { get; set; } = "VND";
    public string? Description { get; set; }
    public int SortOrder { get; set; }
    public bool IsActive { get; set; }
    public int AssignedProjectCount { get; set; }
    public DateTime? CreatedAt { get; set; }
    public DateTime? LastModifiedAt { get; set; }

    public static ResourceRoleResponse From(ResourceRole role, int assignedProjectCount = 0) => new()
    {
        Id = role.Id,
        Code = role.Code,
        Name = role.Name,
        DefaultUnitCost = role.DefaultUnitCost,
        Currency = role.Currency,
        Description = role.Description,
        SortOrder = role.SortOrder,
        IsActive = role.IsActive,
        AssignedProjectCount = assignedProjectCount,
        CreatedAt = role.CreatedAt,
        LastModifiedAt = role.LastModifiedAt
    };
}
