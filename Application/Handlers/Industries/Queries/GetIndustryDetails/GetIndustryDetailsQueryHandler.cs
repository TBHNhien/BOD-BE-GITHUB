using System.Net;
using Application.Common.Constants;
using Application.Common.Models;
using Application.Handlers.Industries.DTOs;
using Application.Interfaces.Repositories.Business;
using MediatR;

namespace Application.Handlers.Industries.Queries.GetIndustryDetails;

public class GetIndustryDetailsQueryHandler(IIndustryRepository industryRepository)
    : IRequestHandler<GetIndustryDetailsQuery, AppResponse<IndustryResponse>>
{
    public async Task<AppResponse<IndustryResponse>> Handle(
        GetIndustryDetailsQuery request, CancellationToken cancellationToken)
    {
        var industry = await industryRepository.FirstOrDefaultAsync<IndustryResponse>(
            predicate: x => x.Id == request.Id,
            asNoTracking: true,
            cancellationToken: cancellationToken);

        return industry == null
            ? AppResponse<IndustryResponse>.Fail(MessageConstants.Industry.NotFound, statusCode: HttpStatusCode.NotFound)
            : AppResponse<IndustryResponse>.Success(industry);
    }
}
