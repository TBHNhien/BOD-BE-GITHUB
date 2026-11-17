using Application.Common.Constants;
using Application.Common.Helpers;
using Application.Common.Models;
using Application.Interfaces.Paginate;
using Application.Interfaces.Repositories.System;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace Application.Handlers.Addresses.Queries.AddressesV2;

public class GetVietnamNewWardsRequest : PaginationRequest, IRequest<AppResponse<IPaginate<GetVietnamNewWardsResponse>>>
{
    public ulong ProvinceId { get; set; }
    public string? Name { get; set; }
}

public class GetVietnamNewWardsResponse
{
    public ulong Id { get; set; }
    public string Code { get; set; } = null!;
    public string Name { get; set; } = null!;
    public string Type { get; set; } = null!;
    public ulong ProvinceId { get; set; }
    public string ProvinceName { get; set; } = null!;
}

public class GetVietnamNewWardsQuery(
    IVietnamWardRepository wardRepository,
    IVietnamProvinceRepository provinceRepository
    ) : IRequestHandler<GetVietnamNewWardsRequest, AppResponse<IPaginate<GetVietnamNewWardsResponse>>>
{
    public async Task<AppResponse<IPaginate<GetVietnamNewWardsResponse>>> Handle(GetVietnamNewWardsRequest request, CancellationToken cancellationToken)
    {
        var province = await provinceRepository.FirstOrDefaultAsync(
            predicate: x => x.Id == request.ProvinceId,
            cancellationToken: cancellationToken);

        if (province == null)
            return AppResponse<IPaginate<GetVietnamNewWardsResponse>>.Fail(MessageConstants.Address.ErrorGetWards);

        var hasSearchInput = !string.IsNullOrWhiteSpace(request.Name);
        var hasValidSearch = SearchNormalizer.HasMinimumCharacters(request.Name);
        var normalizedName = SearchNormalizer.Normalize(request.Name);

        var page = await wardRepository.GetPagingListAsync(
            predicate: x =>
                x.ProvinceCode == province.Code &&
                (
                    !hasSearchInput ||
                    hasValidSearch && x.NameSearchNormalized.Contains(normalizedName)
                ),
            selector: x => new GetVietnamNewWardsResponse
            {
                Id = x.Id,
                Code = x.Code,
                Name = x.Name,
                Type = x.Type,
                ProvinceId = province.Id,
                ProvinceName = province.Name
            },
            orderBy: q => q.OrderBy(x => x.Name),
            page: request.Page,
            size: request.PageSize,
            cancellationToken: cancellationToken
        );

        return AppResponse<IPaginate<GetVietnamNewWardsResponse>>.Success(page);
    }
}
