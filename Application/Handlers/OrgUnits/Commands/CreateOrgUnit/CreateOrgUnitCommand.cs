using Application.Common.Models;
using Application.Handlers.OrgUnits.DTOs;
using MediatR;

namespace Application.Handlers.OrgUnits.Commands.CreateOrgUnit;

public class CreateOrgUnitCommand : IRequest<AppResponse<OrgUnitCreatedResponse>>
{
    public string? Code { get; set; }
    public string Name { get; set; } = string.Empty;
    public string? NameEn { get; set; }
    public ulong? ParentId { get; set; }
    public int Headcount { get; set; }
    public int DisplayOrder { get; set; }
    public bool IsActive { get; set; } = true;
}
