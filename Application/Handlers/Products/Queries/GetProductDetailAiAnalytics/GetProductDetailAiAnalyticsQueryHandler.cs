using System.Net;
using Application.Common.Constants;
using Application.Common.Models;
using Application.Handlers.Products.DTOs;
using Application.Interfaces.Repositories.Business;
using MediatR;

namespace Application.Handlers.Products.Queries.GetProductDetailAiAnalytics;

public class GetProductDetailAiAnalyticsQueryHandler(
    IProductRepository productRepository,
    IProductAiModelRepository aiModelRepository
) : IRequestHandler<GetProductDetailAiAnalyticsQuery, AppResponse<ProductDetailAiAnalyticsResponse>>
{
    public async Task<AppResponse<ProductDetailAiAnalyticsResponse>> Handle(
        GetProductDetailAiAnalyticsQuery request,
        CancellationToken cancellationToken)
    {
        if (!await productRepository.AnyAsync(p => p.Id == request.ProductId, cancellationToken))
            return AppResponse<ProductDetailAiAnalyticsResponse>.Fail(
                MessageConstants.Product.NotFound, statusCode: HttpStatusCode.NotFound);

        if (request.AiModelId.HasValue &&
            !await aiModelRepository.AnyAsync(
                m => m.ProductId == request.ProductId && m.Id == request.AiModelId.Value,
                cancellationToken))
            return AppResponse<ProductDetailAiAnalyticsResponse>.Fail(
                MessageConstants.ProductAiModel.NotFound, statusCode: HttpStatusCode.NotFound);

        var result = await aiModelRepository.GetProductDetailAiAnalyticsAsync(request, cancellationToken);
        return AppResponse<ProductDetailAiAnalyticsResponse>.Success(result);
    }
}
