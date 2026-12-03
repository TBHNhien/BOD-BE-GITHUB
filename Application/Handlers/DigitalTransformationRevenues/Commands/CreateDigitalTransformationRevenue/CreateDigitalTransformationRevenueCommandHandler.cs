using System.Net;
using Application.Common.Models;
using Application.Handlers.DigitalTransformationRevenues.DTOs;
using Application.Interfaces.Persistence;
using Application.Interfaces.Repositories.Business;
using Application.Interfaces.Repositories.System;
using Domain.Entities.Business;
using MediatR;

namespace Application.Handlers.DigitalTransformationRevenues.Commands.CreateDigitalTransformationRevenue;

public class CreateDigitalTransformationRevenueCommandHandler(
    IDigitalTransformationRevenueRepository revenueRepository,
    IVietnamProvinceRepository provinceRepository,
    IUnitOfWork unitOfWork)
    : IRequestHandler<CreateDigitalTransformationRevenueCommand, AppResponse<DigitalTransformationRevenueCreatedResponse>>
{
    public Task<AppResponse<DigitalTransformationRevenueCreatedResponse>> Handle(
        CreateDigitalTransformationRevenueCommand request,
        CancellationToken cancellationToken) =>
        unitOfWork.ExecuteInTransactionAsync(async ct =>
        {
            var provinceExists = await provinceRepository.AnyAsync(x => x.Id == request.ProvinceId, ct);
            if (!provinceExists)
            {
                return AppResponse<DigitalTransformationRevenueCreatedResponse>.Fail(
                    "Tỉnh/Thành phố không tồn tại.",
                    statusCode: HttpStatusCode.BadRequest);
            }

            var duplicate = await revenueRepository.ExistsForProvinceAndPeriodAsync(
                request.ProvinceId,
                request.PeriodStart,
                excludeId: null,
                cancellationToken: ct);

            if (duplicate)
            {
                return AppResponse<DigitalTransformationRevenueCreatedResponse>.Fail(
                    "Tỉnh/Thành phố này đã có dữ liệu doanh thu cho tháng đã chọn.",
                    statusCode: HttpStatusCode.Conflict);
            }

            var entity = new DigitalTransformationRevenue
            {
                ProvinceId = request.ProvinceId,
                PeriodStart = request.PeriodStart,
                Revenue = request.Revenue,
                Notes = string.IsNullOrWhiteSpace(request.Notes) ? null : request.Notes.Trim()
            };

            revenueRepository.Add(entity);
            await revenueRepository.SaveChangesAsync(ct);

            return AppResponse<DigitalTransformationRevenueCreatedResponse>.Success(
                new DigitalTransformationRevenueCreatedResponse { Id = entity.Id },
                "Tạo doanh thu chuyển đổi số thành công.");
        }, cancellationToken: cancellationToken);
}
