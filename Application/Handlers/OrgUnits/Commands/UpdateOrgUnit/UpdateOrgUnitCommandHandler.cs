using System.Net;
using Application.Common.Localization;
using Application.Common.Models;
using Application.Interfaces.Persistence;
using Application.Interfaces.Repositories.Business;
using MediatR;

namespace Application.Handlers.OrgUnits.Commands.UpdateOrgUnit;

public class UpdateOrgUnitCommandHandler(IOrgUnitRepository orgUnitRepository, IUnitOfWork unitOfWork)
    : IRequestHandler<UpdateOrgUnitCommand, AppResponse>
{
    public Task<AppResponse> Handle(UpdateOrgUnitCommand request, CancellationToken cancellationToken) =>
        unitOfWork.ExecuteInTransactionAsync(async ct =>
        {
            var unit = await orgUnitRepository.FirstOrDefaultAsync(
                predicate: x => x.Id == request.Id,
                cancellationToken: ct);

            if (unit == null)
                return AppResponse.Fail(L.Get("OrgUnit_NotFound"), statusCode: HttpStatusCode.NotFound);

            if (request.ParentId.HasValue)
            {
                if (request.ParentId.Value == request.Id)
                    return AppResponse.Fail(L.Get("OrgUnit_CannotBeOwnParent"), statusCode: HttpStatusCode.BadRequest);

                var hierarchy = await orgUnitRepository.GetAllAsync(
                    selector: x => new { x.Id, x.ParentId },
                    asNoTracking: true,
                    cancellationToken: ct);

                var parentLookup = hierarchy.ToDictionary(x => x.Id, x => x.ParentId);
                if (!parentLookup.ContainsKey(request.ParentId.Value))
                    return AppResponse.Fail(L.Get("OrgUnit_ParentNotFound"), statusCode: HttpStatusCode.BadRequest);

                var visited = new HashSet<ulong>();
                ulong? cursor = request.ParentId.Value;
                while (cursor.HasValue && visited.Add(cursor.Value))
                {
                    if (cursor.Value == request.Id)
                    {
                        return AppResponse.Fail(
                            L.Get("OrgUnit_CannotCreateCycle"),
                            statusCode: HttpStatusCode.BadRequest);
                    }

                    cursor = parentLookup.GetValueOrDefault(cursor.Value);
                }
            }

            unit.Name = request.Name.Trim();
            unit.NameEn = string.IsNullOrWhiteSpace(request.NameEn) ? null : request.NameEn.Trim();
            unit.ParentId = request.ParentId;
            unit.Headcount = request.Headcount;
            unit.DisplayOrder = request.DisplayOrder;
            unit.IsActive = request.IsActive;

            return AppResponse.Success(L.Get("OrgUnit_UpdatedSuccess"));
        }, cancellationToken: cancellationToken);
}
