using Application.Common.Models;
using Application.Handlers.Dashboard.DTOs;
using Application.Handlers.Hr.DTOs;
using MediatR;

namespace Application.Handlers.Dashboard.Queries.GetExecutiveHrOverview;

public class GetExecutiveHrOverviewQuery : ExecutiveDashboardFilterRequest, IRequest<AppResponse<ExecutiveHrOverviewResponse>>
{
}
