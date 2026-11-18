using System.Net;
using Application.Common.Constants;
using Application.Common.Models;
using Application.Handlers.Products.DTOs;
using Application.Interfaces.Repositories.Business;
using MediatR;

namespace Application.Handlers.Products.Queries.GetProductDetails;

public class GetProductDetailsQueryHandler(IProductRepository productRepository)
    : IRequestHandler<GetProductDetailsQuery, AppResponse<ProductResponse>>
{
    public async Task<AppResponse<ProductResponse>> Handle(
        GetProductDetailsQuery request, CancellationToken cancellationToken)
    {
        var product = await productRepository.FirstOrDefaultAsync<ProductResponse>(
            predicate: x => x.Id == request.Id,
            asNoTracking: true,
            cancellationToken: cancellationToken);

        return product == null
            ? AppResponse<ProductResponse>.Fail(MessageConstants.Product.NotFound, statusCode: HttpStatusCode.NotFound)
            : AppResponse<ProductResponse>.Success(product);
    }
}
