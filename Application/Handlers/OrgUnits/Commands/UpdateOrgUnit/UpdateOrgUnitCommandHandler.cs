using System.Net;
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
                return AppResponse.Fail("Không tìm thấy đơn vị tổ chức.", statusCode: HttpStatusCode.NotFound);

            if (request.ParentId.HasValue)
            {
                if (request.ParentId.Value == request.Id)
                    return AppResponse.Fail("Đơn vị không thể tự làm đơn vị cha của chính mình.", statusCode: HttpStatusCode.BadRequest);

                var hierarchy = await orgUnitRepository.GetAllAsync(
                    selector: x => new { x.Id, x.ParentId },
                    asNoTracking: true,
                    cancellationToken: ct);

                var parentLookup = hierarchy.ToDictionary(x => x.Id, x => x.ParentId);
                if (!parentLookup.ContainsKey(request.ParentId.Value))
                    return AppResponse.Fail("Đơn vị cha không tồn tại.", statusCode: HttpStatusCode.BadRequest);

                var visited = new HashSet<ulong>();
                ulong? cursor = request.ParentId.Value;
                while (cursor.HasValue && visited.Add(cursor.Value))
                {
                    if (cursor.Value == request.Id)
                    {
                        return AppResponse.Fail(
                            "Không thể chọn đơn vị trực thuộc làm đơn vị cha vì sẽ tạo vòng lặp.",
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

            return AppResponse.Success("Cập nhật đơn vị tổ chức thành công.");
        }, cancellationToken: cancellationToken);
}
