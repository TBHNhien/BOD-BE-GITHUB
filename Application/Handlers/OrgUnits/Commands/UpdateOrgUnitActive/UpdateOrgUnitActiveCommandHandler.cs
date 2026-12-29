using System.Net;
using Application.Common.Localization;
using Application.Common.Models;
using Application.Interfaces.Persistence;
using Application.Interfaces.Repositories.Business;
using MediatR;

namespace Application.Handlers.OrgUnits.Commands.UpdateOrgUnitActive;

public class UpdateOrgUnitActiveCommandHandler(IOrgUnitRepository orgUnitRepository, IUnitOfWork unitOfWork)
    : IRequestHandler<UpdateOrgUnitActiveCommand, AppResponse>
{
    public Task<AppResponse> Handle(UpdateOrgUnitActiveCommand request, CancellationToken cancellationToken) =>
        unitOfWork.ExecuteInTransactionAsync(async ct =>
        {
            var unit = await orgUnitRepository.FirstOrDefaultAsync(
                predicate: x => x.Id == request.Id,
                cancellationToken: ct);

            if (unit == null)
                return AppResponse.Fail(L.Get("OrgUnit_NotFound"), statusCode: HttpStatusCode.NotFound);

            unit.IsActive = request.IsActive;

            var message = request.IsActive
                ? L.Get("OrgUnit_ActivatedSuccess")
                : L.Get("OrgUnit_DeactivatedSuccess");

            return AppResponse.Success(message);
        }, cancellationToken: cancellationToken);
}
