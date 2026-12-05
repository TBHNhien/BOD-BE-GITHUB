using Application.Common.Models;
using MediatR;

namespace Application.Handlers.Roles.Queries.GetRoleDetails;

public class GetRoleDetailsQuery : IRequest<AppResponse<GetRoleDetailsResponse>>
{
    public ulong Id { get; set; }
}

public class GetRoleDetailsResponse
{
    public required ulong Id { get; set; }
    public required string Name { get; set; }
    public required string NameEn { get; set; }
    public required string Code { get; set; }
    public string? Description { get; set; }
    public bool IsActive { get; set; }
    public DateTime? CreatedAt { get; set; }
    public required List<PolicyDTO> RolePolicies { get; set; }
}

public class PolicyDTO
{
    public string? Module { get; set; }
    public string Name { get; set; } = string.Empty;
    public string Code { get; set; } = string.Empty;
    public string NameEn { get; set; } = string.Empty;
    public string ModuleName { get; set; } = string.Empty;
    public string ModuleNameEn { get; set; } = string.Empty;
    public int ModuleOrder { get; set; }
    public string? Description { get; set; }
}
