using System.Net;
using Application.Common.Localization;
using Application.Common.Models;
using Application.Handlers.OrgUnits.DTOs;
using Application.Interfaces.Repositories.Business;
using MediatR;

namespace Application.Handlers.OrgUnits.Queries.GetOrgUnitDetails;

public class GetOrgUnitDetailsQueryHandler(IOrgUnitRepository orgUnitRepository)
    : IRequestHandler<GetOrgUnitDetailsQuery, AppResponse<OrgUnitResponse>>
{
    public async Task<AppResponse<OrgUnitResponse>> Handle(
        GetOrgUnitDetailsQuery request,
        CancellationToken cancellationToken)
    {
        var item = await orgUnitRepository.FirstOrDefaultAsync(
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
            predicate: x => x.Id == request.Id,
            asNoTracking: true,
            cancellationToken: cancellationToken);

        if (item == null)
            return AppResponse<OrgUnitResponse>.Fail(L.Get("OrgUnit_NotFound"), statusCode: HttpStatusCode.NotFound);

        return AppResponse<OrgUnitResponse>.Success(item);
    }
}
