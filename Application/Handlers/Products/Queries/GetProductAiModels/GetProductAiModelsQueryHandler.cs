using System.Net;
using Application.Common.Constants;
using Application.Common.Models;
using Application.Handlers.Products.DTOs;
using Application.Interfaces.Repositories.Business;
using MediatR;

namespace Application.Handlers.Products.Queries.GetProductAiModels;

public class GetProductAiModelsQueryHandler(
    IProductRepository productRepository,
    IProductAiModelRepository aiModelRepository
) : IRequestHandler<GetProductAiModelsQuery, AppResponse<List<ProductAiModelResponse>>>
{
    public async Task<AppResponse<List<ProductAiModelResponse>>> Handle(
        GetProductAiModelsQuery request,
        CancellationToken cancellationToken)
    {
        if (!await productRepository.AnyAsync(p => p.Id == request.ProductId, cancellationToken))
            return AppResponse<List<ProductAiModelResponse>>.Fail(
                MessageConstants.Product.NotFound, statusCode: HttpStatusCode.NotFound);

        var items = await aiModelRepository.GetByProductWithSummaryAsync(
            request.ProductId,
            request.Status,
            request.FromDate,
            request.ToDate,
            cancellationToken);

        return AppResponse<List<ProductAiModelResponse>>.Success(items);
    }
}
