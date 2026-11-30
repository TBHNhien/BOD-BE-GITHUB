using Application.Common.Models;
using Application.Handlers.Hr.DTOs;
using Application.Interfaces.Services;
using MediatR;

namespace Application.Handlers.Dashboard.Queries.GetExecutiveHrOverview;

public class GetExecutiveHrOverviewQueryHandler(IExecutiveDashboardService dashboardService)
    : IRequestHandler<GetExecutiveHrOverviewQuery, AppResponse<ExecutiveHrOverviewResponse>>
{
    public async Task<AppResponse<ExecutiveHrOverviewResponse>> Handle(
        GetExecutiveHrOverviewQuery request,
        CancellationToken cancellationToken)
    {
        var result = await dashboardService.GetHrOverviewAsync(request, cancellationToken);
        return AppResponse<ExecutiveHrOverviewResponse>.Success(result);
    }
}
