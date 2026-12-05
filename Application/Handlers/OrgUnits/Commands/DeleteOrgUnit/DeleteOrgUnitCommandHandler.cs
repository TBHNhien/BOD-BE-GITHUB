using System.Net;
using Application.Common.Models;
using Application.Interfaces.Persistence;
using Application.Interfaces.Repositories.Business;
using MediatR;

namespace Application.Handlers.OrgUnits.Commands.DeleteOrgUnit;

public class DeleteOrgUnitCommandHandler(IOrgUnitRepository orgUnitRepository, IUnitOfWork unitOfWork)
    : IRequestHandler<DeleteOrgUnitCommand, AppResponse>
{
    public Task<AppResponse> Handle(DeleteOrgUnitCommand request, CancellationToken cancellationToken) =>
        unitOfWork.ExecuteInTransactionAsync(async ct =>
        {
            var unit = await orgUnitRepository.FirstOrDefaultAsync(
                predicate: x => x.Id == request.Id,
                cancellationToken: ct);

            if (unit == null)
                return AppResponse.Fail("Không tìm thấy đơn vị tổ chức.", statusCode: HttpStatusCode.NotFound);

            var hasChildren = await orgUnitRepository.AnyAsync(x => x.ParentId == request.Id, ct);
            if (hasChildren)
            {
                return AppResponse.Fail(
                    "Không thể xóa đơn vị đang có đơn vị trực thuộc. Vui lòng chuyển hoặc xóa đơn vị con trước.",
                    statusCode: HttpStatusCode.Conflict);
            }

            orgUnitRepository.Remove(unit);
            return AppResponse.Success("Xóa đơn vị tổ chức thành công.");
        }, cancellationToken: cancellationToken);
}
