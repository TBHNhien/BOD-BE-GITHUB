using Application.Common.Models;
using Application.Handlers.OrgUnits.DTOs;
using MediatR;

namespace Application.Handlers.OrgUnits.Queries.GetOrgUnits;

public class GetOrgUnitsQuery : IRequest<AppResponse<List<OrgUnitResponse>>>
{
    public string? Q { get; set; }
    public bool? IsActive { get; set; }
}
