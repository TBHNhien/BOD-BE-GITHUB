using Application.Common.Models;
using Application.Handlers.Dashboard.DTOs;
using Application.Interfaces.Services;
using MediatR;

namespace Application.Handlers.Dashboard.Queries.GetExecutiveOverview;

public class GetExecutiveOverviewQueryHandler(IExecutiveDashboardService dashboardService)
    : IRequestHandler<GetExecutiveOverviewQuery, AppResponse<ExecutiveOverviewResponse>>
{
    public async Task<AppResponse<ExecutiveOverviewResponse>> Handle(
        GetExecutiveOverviewQuery request,
        CancellationToken cancellationToken)
    {
        var result = await dashboardService.GetOverviewAsync(request, cancellationToken);
        return AppResponse<ExecutiveOverviewResponse>.Success(result);
    }
}
