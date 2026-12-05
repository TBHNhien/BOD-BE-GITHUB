using System.Net;
using Application.Common.Constants;
using Application.Common.Models;
using Application.Handlers.Partners.DTOs;
using Application.Interfaces.Repositories.Business;
using MediatR;

namespace Application.Handlers.Partners.Queries.GetPartnerProducts;

public class GetPartnerProductsQueryHandler(IPartnerRepository partnerRepository)
    : IRequestHandler<GetPartnerProductsQuery, AppResponse<List<PartnerProductResponse>>>
{
    public async Task<AppResponse<List<PartnerProductResponse>>> Handle(
        GetPartnerProductsQuery request, CancellationToken cancellationToken)
    {
        if (!await partnerRepository.AnyAsync(p => p.Id == request.Id, cancellationToken))
            return AppResponse<List<PartnerProductResponse>>.Fail(
                MessageConstants.Partner.NotFound, statusCode: HttpStatusCode.NotFound);

        return AppResponse<List<PartnerProductResponse>>.Success(
            await partnerRepository.GetPartnerProductsAsync(request.Id, cancellationToken));
    }
}
