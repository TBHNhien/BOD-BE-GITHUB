using System.Net;
using Application.Common.Localization;
using Application.Common.Models;
using Application.Interfaces.Persistence;
using Application.Interfaces.Repositories.Business;
using MediatR;

namespace Application.Handlers.OrgUnits.Commands.UpdateOrgUnitHeadcount;

public class UpdateOrgUnitHeadcountCommandHandler(IOrgUnitRepository orgUnitRepository, IUnitOfWork unitOfWork)
    : IRequestHandler<UpdateOrgUnitHeadcountCommand, AppResponse>
{
    public Task<AppResponse> Handle(UpdateOrgUnitHeadcountCommand request, CancellationToken cancellationToken) =>
        unitOfWork.ExecuteInTransactionAsync(async ct =>
        {
            var unit = await orgUnitRepository.FirstOrDefaultAsync(
                predicate: x => x.Id == request.Id,
                cancellationToken: ct);

            if (unit == null)
                return AppResponse.Fail(L.Get("OrgUnit_NotFound"), statusCode: HttpStatusCode.NotFound);

            unit.Headcount = request.Headcount;

            return AppResponse.Success(L.Get("OrgUnit_HeadcountUpdatedSuccess"));
        }, cancellationToken: cancellationToken);
}
