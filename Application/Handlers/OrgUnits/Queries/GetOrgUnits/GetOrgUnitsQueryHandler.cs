using Application.Common.Extensions;
using Application.Common.Helpers;
using Application.Common.Models;
using Application.Handlers.OrgUnits.DTOs;
using Application.Interfaces.Repositories.Business;
using Domain.Entities.Business;
using MediatR;

namespace Application.Handlers.OrgUnits.Queries.GetOrgUnits;

public class GetOrgUnitsQueryHandler(IOrgUnitRepository orgUnitRepository)
    : IRequestHandler<GetOrgUnitsQuery, AppResponse<List<OrgUnitResponse>>>
{
    public async Task<AppResponse<List<OrgUnitResponse>>> Handle(
        GetOrgUnitsQuery request,
        CancellationToken cancellationToken)
    {
        var search = SearchNormalizer.BuildVietnameseTextSearchPredicate<OrgUnit>(
            request.Q,
            x => x.Code,
            x => x.Name,
            x => x.NameEn);

        var items = await orgUnitRepository.GetAllAsync(
            selector: x => new OrgUnitResponse
            {
                Id = x.Id,
                Code = x.Code,
                Name = x.Name,
                NameEn = x.NameEn,
                ParentId = x.ParentId,
                ParentCode = x.Parent != null ? x.Parent.Code : null,
                ParentName = x.Parent != null ? x.Parent.Name : null,
                Headcount = x.Headcount,
                DisplayOrder = x.DisplayOrder,
                IsActive = x.IsActive,
                CreatedAt = x.CreatedAt,
                UpdatedAt = x.LastModifiedAt
            },
            predicate: search.AndAlso(x => !request.IsActive.HasValue || x.IsActive == request.IsActive.Value),
            orderBy: q => q.OrderBy(x => x.DisplayOrder).ThenBy(x => x.Id),
            asNoTracking: true,
            cancellationToken: cancellationToken);

        return AppResponse<List<OrgUnitResponse>>.Success(items);
    }
}
