using System.Net;
using Application.Common.Models;
using Application.Interfaces.Persistence;
using Application.Interfaces.Repositories.Business;
using Application.Interfaces.Repositories.System;
using MediatR;

namespace Application.Handlers.DigitalTransformationRevenues.Commands.UpdateDigitalTransformationRevenue;

public class UpdateDigitalTransformationRevenueCommandHandler(
    IDigitalTransformationRevenueRepository revenueRepository,
    IVietnamProvinceRepository provinceRepository,
    IUnitOfWork unitOfWork)
    : IRequestHandler<UpdateDigitalTransformationRevenueCommand, AppResponse>
{
    public Task<AppResponse> Handle(
        UpdateDigitalTransformationRevenueCommand request,
        CancellationToken cancellationToken) =>
        unitOfWork.ExecuteInTransactionAsync(async ct =>
        {
            var entity = await revenueRepository.FirstOrDefaultAsync(
                predicate: x => x.Id == request.Id,
                cancellationToken: ct);

            if (entity == null)
                return AppResponse.Fail("Không tìm thấy bản ghi doanh thu chuyển đổi số.", statusCode: HttpStatusCode.NotFound);

            if (entity.ProvinceId != request.ProvinceId)
            {
                var provinceExists = await provinceRepository.AnyAsync(x => x.Id == request.ProvinceId, ct);
                if (!provinceExists)
                    return AppResponse.Fail("Tỉnh/Thành phố không tồn tại.", statusCode: HttpStatusCode.BadRequest);
            }

            var duplicate = await revenueRepository.ExistsForProvinceAndPeriodAsync(
                request.ProvinceId,
                request.PeriodStart,
                excludeId: request.Id,
                cancellationToken: ct);

            if (duplicate)
            {
                return AppResponse.Fail(
                    "Tỉnh/Thành phố này đã có dữ liệu doanh thu cho tháng đã chọn.",
                    statusCode: HttpStatusCode.Conflict);
            }

            entity.ProvinceId = request.ProvinceId;
            entity.PeriodStart = request.PeriodStart;
            entity.Revenue = request.Revenue;
            entity.Notes = string.IsNullOrWhiteSpace(request.Notes) ? null : request.Notes.Trim();

            return AppResponse.Success("Cập nhật doanh thu chuyển đổi số thành công.");
        }, cancellationToken: cancellationToken);
}
