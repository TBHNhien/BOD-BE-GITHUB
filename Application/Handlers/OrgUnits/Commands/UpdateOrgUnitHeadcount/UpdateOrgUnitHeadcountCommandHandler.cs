using System.Net;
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
                return AppResponse.Fail("Không tìm thấy đơn vị tổ chức.", statusCode: HttpStatusCode.NotFound);

            unit.Headcount = request.Headcount;

            return AppResponse.Success("Cập nhật số lượng nhân sự thành công.");
        }, cancellationToken: cancellationToken);
}
