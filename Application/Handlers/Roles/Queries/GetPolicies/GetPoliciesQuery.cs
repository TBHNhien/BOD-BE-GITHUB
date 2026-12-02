using Application.Common.Models;
using Domain.Entities.Base;
using Domain.Entities.System;
using MediatR;

namespace Application.Handlers.Roles.Queries.GetPolicies;

public class GetPoliciesQuery : IRequest<AppResponse<List<GetPoliciesResponse>>>;

public class GetPoliciesResponse : ModificationAuditedEntity
{
    public string Code { get; set; } = string.Empty;
    public string NameEn { get; set; } = string.Empty;
    public string ModuleName { get; set; } = string.Empty;
    public string ModuleNameEn { get; set; } = string.Empty;
    public int ModuleOrder { get; set; }
    public string Name { get; set; } = string.Empty;
    public string? Description { get; set; }
    public string? Module { get; set; }
    public bool IsActive { get; set; }
    public bool IsSystemPolicy { get; set; }
    public List<RolePolicyDto> RolePolicies { get; set; } = [];
}

public class RolePolicyDto
{
    public string RoleId { get; set; } = string.Empty;
    public string RoleName { get; set; } = string.Empty;
}