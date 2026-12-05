using Application.Common.Models;
using Application.Handlers.Products.DTOs;
using Application.Interfaces.Repositories.Business;
using MediatR;

namespace Application.Handlers.Products.Queries.GetProductAnalytics;

public class GetProductAnalyticsQueryHandler(IProductRepository productRepository)
    : IRequestHandler<GetProductAnalyticsQuery, AppResponse<ProductAnalyticsResponse>>
{
    public async Task<AppResponse<ProductAnalyticsResponse>> Handle(
        GetProductAnalyticsQuery request,
        CancellationToken cancellationToken)
    {
        var analytics = await productRepository.GetProductAnalyticsAsync(request, cancellationToken);
        return AppResponse<ProductAnalyticsResponse>.Success(analytics);
    }
}
