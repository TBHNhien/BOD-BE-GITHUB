using Application.Handlers.Dashboard.DTOs;
using Application.Handlers.Hr.DTOs;

namespace Application.Interfaces.Services;

public interface IExecutiveDashboardService
{
    Task<ExecutiveOverviewResponse> GetOverviewAsync(
        ExecutiveDashboardFilterRequest filter,
        CancellationToken cancellationToken = default);

    Task<ExecutivePortfolioResponse> GetPortfolioAsync(
        ExecutiveDashboardFilterRequest filter,
        CancellationToken cancellationToken = default);

    Task<ExecutiveHrOverviewResponse> GetHrOverviewAsync(
        ExecutiveDashboardFilterRequest filter,
        CancellationToken cancellationToken = default);

    Task<ExecutiveCustomerSegmentsResponse> GetCustomerSegmentsAsync(
        ExecutiveDashboardFilterRequest filter,
        CancellationToken cancellationToken = default);
}
