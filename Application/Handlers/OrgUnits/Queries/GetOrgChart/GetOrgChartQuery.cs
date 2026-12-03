using Application.Common.Models;
using Application.Handlers.OrgUnits.DTOs;
using MediatR;

namespace Application.Handlers.OrgUnits.Queries.GetOrgChart;

public class GetOrgChartQuery : IRequest<AppResponse<List<OrgChartNodeDto>>>
{
    public bool IncludeInactive { get; set; }
}
