using Application.Common.Models;
using Application.Handlers.SaasPortfolio.DTOs;
using Application.Interfaces.Services;
using MediatR;

namespace Application.Handlers.SaasPortfolio.Queries.GetSaasPortfolio;

public class GetSaasPortfolioQueryHandler(ISaasPortfolioService service)
    : IRequestHandler<GetSaasPortfolioQuery, AppResponse<SaasPortfolioResponse>>
{
    public async Task<AppResponse<SaasPortfolioResponse>> Handle(
        GetSaasPortfolioQuery request,
        CancellationToken cancellationToken)
    {
        var response = await service.GetPortfolioAsync(request, cancellationToken);
        return AppResponse<SaasPortfolioResponse>.Success(response);
    }
}
