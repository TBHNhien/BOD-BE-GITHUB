using System.Net;
using Application.Common.Constants;
using Application.Common.Models;
using Application.Handlers.SaasPortfolio.DTOs;
using Application.Interfaces.Services;
using MediatR;

namespace Application.Handlers.SaasPortfolio.Queries.GetSaasProductOverview;

public class GetSaasProductOverviewQueryHandler(ISaasPortfolioService service)
    : IRequestHandler<GetSaasProductOverviewQuery, AppResponse<SaasProductOverviewResponse>>
{
    public async Task<AppResponse<SaasProductOverviewResponse>> Handle(
        GetSaasProductOverviewQuery request,
        CancellationToken cancellationToken)
    {
        var response = await service.GetProductOverviewAsync(request, cancellationToken);
        return response == null
            ? AppResponse<SaasProductOverviewResponse>.Fail(
                MessageConstants.Product.NotFound,
                statusCode: HttpStatusCode.NotFound)
            : AppResponse<SaasProductOverviewResponse>.Success(response);
    }
}
