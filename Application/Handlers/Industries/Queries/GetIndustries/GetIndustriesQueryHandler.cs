using Application.Common.Models;
using Application.Handlers.Industries.DTOs;
using Application.Interfaces.Repositories.Business;
using MediatR;

namespace Application.Handlers.Industries.Queries.GetIndustries;

public class GetIndustriesQueryHandler(IProductRepository productRepository)
    : IRequestHandler<GetIndustriesQuery, AppResponse<List<IndustryLookupResponse>>>
{
    public async Task<AppResponse<List<IndustryLookupResponse>>> Handle(
        GetIndustriesQuery request, CancellationToken cancellationToken) =>
        AppResponse<List<IndustryLookupResponse>>.Success(
            await productRepository.GetIndustryLookupsAsync(cancellationToken));
}
