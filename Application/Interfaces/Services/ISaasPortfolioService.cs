using Application.Handlers.SaasPortfolio.DTOs;
using Application.Handlers.SaasPortfolio.Queries.GetSaasPortfolio;
using Application.Handlers.SaasPortfolio.Queries.GetSaasProductOverview;

namespace Application.Interfaces.Services;

public interface ISaasPortfolioService
{
    Task<SaasPortfolioResponse> GetPortfolioAsync(
        GetSaasPortfolioQuery query,
        CancellationToken cancellationToken = default);

    Task<SaasProductOverviewResponse?> GetProductOverviewAsync(
        GetSaasProductOverviewQuery query,
        CancellationToken cancellationToken = default);
}
