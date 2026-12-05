using Application.Common.Helpers;
using Application.Common.Models;
using Application.Interfaces.Paginate;
using Application.Interfaces.Repositories.System;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace Application.Handlers.Addresses.Queries.AddressesV2;


public class GetVietnamNewProvincesRequest : PaginationRequest, IRequest<AppResponse<IPaginate<GetVietnamNewProvincesResponse>>>
{
    public string? Name { get; set; }
    public string? Code { get; set; }
}

public class GetVietnamNewProvincesResponse
{
    public ulong Id { get; set; }
    public string Code { get; set; } = null!;
    public string Name { get; set; } = null!;
    public string Type { get; set; } = null!;
}


public class GetVietnamNewProvincesQuery(
    IVietnamProvinceRepository provinceRepository
    ) : IRequestHandler<GetVietnamNewProvincesRequest, AppResponse<IPaginate<GetVietnamNewProvincesResponse>>>
{
    public async Task<AppResponse<IPaginate<GetVietnamNewProvincesResponse>>> Handle(GetVietnamNewProvincesRequest request, CancellationToken cancellationToken)
    {
        var code = request.Code?.Trim();
        var hasSearchInput = !string.IsNullOrWhiteSpace(request.Name);
        var hasValidSearch = SearchNormalizer.HasMinimumCharacters(request.Name);
        var normalizedName = SearchNormalizer.Normalize(request.Name);

        var page = await provinceRepository.GetPagingListAsync(
            predicate: x =>
                (string.IsNullOrWhiteSpace(code) || x.Code == code) &&
                (
                    !hasSearchInput ||
                    hasValidSearch && x.NameSearchNormalized.Contains(normalizedName)
                ),
            selector: x => new GetVietnamNewProvincesResponse
            {
                Id = x.Id,
                Code = x.Code,
                Name = x.Name,
                Type = x.Type
            },
            orderBy: q => q.OrderBy(x => x.Name),
            page: request.Page,
            size: request.PageSize,
            cancellationToken: cancellationToken
        );

        return AppResponse<IPaginate<GetVietnamNewProvincesResponse>>.Success(page);
    }
}

