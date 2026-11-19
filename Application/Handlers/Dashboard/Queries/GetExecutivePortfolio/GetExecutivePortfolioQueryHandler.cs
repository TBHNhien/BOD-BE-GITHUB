using Application.Common.Models;
using Application.Handlers.Dashboard.DTOs;
using Application.Interfaces.Services;
using MediatR;

namespace Application.Handlers.Dashboard.Queries.GetExecutivePortfolio;

public class GetExecutivePortfolioQueryHandler(IExecutiveDashboardService dashboardService)
    : IRequestHandler<GetExecutivePortfolioQuery, AppResponse<ExecutivePortfolioResponse>>
{
    public async Task<AppResponse<ExecutivePortfolioResponse>> Handle(
        GetExecutivePortfolioQuery request,
        CancellationToken cancellationToken)
    {
        var result = await dashboardService.GetPortfolioAsync(request, cancellationToken);
        return AppResponse<ExecutivePortfolioResponse>.Success(result);
    }
}
