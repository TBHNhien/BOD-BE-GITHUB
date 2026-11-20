using System.Net;
using Application.Common.Constants;
using Application.Common.Models;
using Application.Handlers.Products.DTOs;
using Application.Interfaces.Repositories.Business;
using MediatR;

namespace Application.Handlers.Products.Queries.GetProductPartners;

public class GetProductPartnersQueryHandler(IProductRepository productRepository)
    : IRequestHandler<GetProductPartnersQuery, AppResponse<List<ProductPartnerResponse>>>
{
    public async Task<AppResponse<List<ProductPartnerResponse>>> Handle(
        GetProductPartnersQuery request, CancellationToken cancellationToken)
    {
        if (!await productRepository.AnyAsync(p => p.Id == request.Id, cancellationToken))
            return AppResponse<List<ProductPartnerResponse>>.Fail(
                MessageConstants.Product.NotFound, statusCode: HttpStatusCode.NotFound);

        return AppResponse<List<ProductPartnerResponse>>.Success(
            await productRepository.GetProductPartnersAsync(request.Id, cancellationToken));
    }
}
