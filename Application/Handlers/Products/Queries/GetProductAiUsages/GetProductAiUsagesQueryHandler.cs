using System.Net;
using Application.Common.Constants;
using Application.Common.Models;
using Application.Handlers.Products.DTOs;
using Application.Interfaces.Paginate;
using Application.Interfaces.Repositories.Business;
using MediatR;

namespace Application.Handlers.Products.Queries.GetProductAiUsages;

public class GetProductAiUsagesQueryHandler(
    IProductRepository productRepository,
    IProductAiModelRepository aiModelRepository,
    IProductAiUsageRepository aiUsageRepository
) : IRequestHandler<GetProductAiUsagesQuery, AppResponse<IPaginate<ProductAiUsageResponse>>>
{
    public async Task<AppResponse<IPaginate<ProductAiUsageResponse>>> Handle(
        GetProductAiUsagesQuery request,
        CancellationToken cancellationToken)
    {
        if (!await productRepository.AnyAsync(p => p.Id == request.ProductId, cancellationToken))
            return AppResponse<IPaginate<ProductAiUsageResponse>>.Fail(
                MessageConstants.Product.NotFound, statusCode: HttpStatusCode.NotFound);

        if (request.AiModelId.HasValue &&
            !await aiModelRepository.AnyAsync(
                m => m.ProductId == request.ProductId && m.Id == request.AiModelId.Value,
                cancellationToken))
            return AppResponse<IPaginate<ProductAiUsageResponse>>.Fail(
                MessageConstants.ProductAiModel.NotFound, statusCode: HttpStatusCode.NotFound);

        var items = await aiUsageRepository.GetPagedByProductAsync(
            request.ProductId,
            request.AiModelId,
            request.Search,
            request.FromDate,
            request.ToDate,
            request.Page,
            request.PageSize,
            cancellationToken);

        return AppResponse<IPaginate<ProductAiUsageResponse>>.Success(items);
    }
}
