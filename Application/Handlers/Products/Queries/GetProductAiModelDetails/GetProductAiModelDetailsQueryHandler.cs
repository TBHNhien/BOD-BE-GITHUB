using System.Net;
using Application.Common.Constants;
using Application.Common.Models;
using Application.Handlers.Products.DTOs;
using Application.Interfaces.Repositories.Business;
using MediatR;

namespace Application.Handlers.Products.Queries.GetProductAiModelDetails;

public class GetProductAiModelDetailsQueryHandler(
    IProductRepository productRepository,
    IProductAiModelRepository aiModelRepository
) : IRequestHandler<GetProductAiModelDetailsQuery, AppResponse<ProductAiModelResponse>>
{
    public async Task<AppResponse<ProductAiModelResponse>> Handle(
        GetProductAiModelDetailsQuery request,
        CancellationToken cancellationToken)
    {
        if (!await productRepository.AnyAsync(p => p.Id == request.ProductId, cancellationToken))
            return AppResponse<ProductAiModelResponse>.Fail(
                MessageConstants.Product.NotFound, statusCode: HttpStatusCode.NotFound);

        var item = await aiModelRepository.GetDetailsWithSummaryAsync(
            request.ProductId,
            request.AiModelId,
            request.FromDate,
            request.ToDate,
            cancellationToken);

        return item == null
            ? AppResponse<ProductAiModelResponse>.Fail(
                MessageConstants.ProductAiModel.NotFound, statusCode: HttpStatusCode.NotFound)
            : AppResponse<ProductAiModelResponse>.Success(item);
    }
}
