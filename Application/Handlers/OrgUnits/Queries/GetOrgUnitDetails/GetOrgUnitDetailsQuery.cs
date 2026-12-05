using Application.Common.Models;
using Application.Handlers.OrgUnits.DTOs;
using MediatR;

namespace Application.Handlers.OrgUnits.Queries.GetOrgUnitDetails;

public class GetOrgUnitDetailsQuery : IRequest<AppResponse<OrgUnitResponse>>
{
    public ulong Id { get; set; }
}
