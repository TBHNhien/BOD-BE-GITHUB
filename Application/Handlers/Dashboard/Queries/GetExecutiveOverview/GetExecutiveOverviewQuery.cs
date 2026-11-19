using Application.Common.Models;
using Application.Handlers.Dashboard.DTOs;
using MediatR;

namespace Application.Handlers.Dashboard.Queries.GetExecutiveOverview;

public class GetExecutiveOverviewQuery : ExecutiveDashboardFilterRequest, IRequest<AppResponse<ExecutiveOverviewResponse>>
{
}
