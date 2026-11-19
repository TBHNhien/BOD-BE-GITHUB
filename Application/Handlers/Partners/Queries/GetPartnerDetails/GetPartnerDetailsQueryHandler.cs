using System.Net;
using Application.Common.Constants;
using Application.Common.Models;
using Application.Handlers.Partners.DTOs;
using Application.Interfaces.Repositories.Business;
using MediatR;

namespace Application.Handlers.Partners.Queries.GetPartnerDetails;

public class GetPartnerDetailsQueryHandler(IPartnerRepository partnerRepository)
    : IRequestHandler<GetPartnerDetailsQuery, AppResponse<PartnerDetailResponse>>
{
    public async Task<AppResponse<PartnerDetailResponse>> Handle(
        GetPartnerDetailsQuery request, CancellationToken cancellationToken)
    {
        var partner = await partnerRepository.FirstOrDefaultAsync<PartnerDetailResponse>(
            predicate: x => x.Id == request.Id,
            asNoTracking: true,
            cancellationToken: cancellationToken);

        return partner == null
            ? AppResponse<PartnerDetailResponse>.Fail(MessageConstants.Partner.NotFound, statusCode: HttpStatusCode.NotFound)
            : AppResponse<PartnerDetailResponse>.Success(partner);
    }
}
