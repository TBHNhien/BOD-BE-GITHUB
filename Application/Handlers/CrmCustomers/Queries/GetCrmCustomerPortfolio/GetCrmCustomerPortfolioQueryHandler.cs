using Application.Common.Models;
using Application.Handlers.CrmAnalytics.DTOs;
using Application.Interfaces.Services;
using MediatR;

namespace Application.Handlers.CrmCustomers.Queries.GetCrmCustomerPortfolio;

public class GetCrmCustomerPortfolioQueryHandler(ICrmQueryService crmQueryService)
    : IRequestHandler<GetCrmCustomerPortfolioQuery, AppResponse<CrmCustomerPortfolioResponse>>
{
    public async Task<AppResponse<CrmCustomerPortfolioResponse>> Handle(
        GetCrmCustomerPortfolioQuery request,
        CancellationToken cancellationToken)
    {
        var result = await crmQueryService.GetCustomerPortfolioAsync(request, cancellationToken: cancellationToken);
        return AppResponse<CrmCustomerPortfolioResponse>.Success(result);
    }
}
