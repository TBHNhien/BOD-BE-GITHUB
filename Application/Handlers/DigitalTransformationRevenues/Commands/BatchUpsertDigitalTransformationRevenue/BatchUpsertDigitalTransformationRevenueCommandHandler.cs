using System.Net;
using Application.Common.Models;
using Application.Handlers.DigitalTransformationRevenues.DTOs;
using Application.Interfaces.Persistence;
using Application.Interfaces.Repositories.Business;
using Application.Interfaces.Repositories.System;
using Domain.Entities.Business;
using MediatR;

namespace Application.Handlers.DigitalTransformationRevenues.Commands.BatchUpsertDigitalTransformationRevenue;

public class BatchUpsertDigitalTransformationRevenueCommandHandler(
    IDigitalTransformationRevenueRepository revenueRepository,
    IVietnamProvinceRepository provinceRepository,
    IUnitOfWork unitOfWork)
    : IRequestHandler<BatchUpsertDigitalTransformationRevenueCommand, AppResponse<DigitalTransformationRevenueBatchResultDto>>
{
    public Task<AppResponse<DigitalTransformationRevenueBatchResultDto>> Handle(
        BatchUpsertDigitalTransformationRevenueCommand request,
        CancellationToken cancellationToken) =>
        unitOfWork.ExecuteInTransactionAsync(async ct =>
        {
            var provinceIds = request.Items
                .Select(x => x.ProvinceId)
                .Distinct()
                .ToList();

            var existingProvinceIds = (await provinceRepository.GetAllAsync(
                selector: x => x.Id,
                predicate: x => provinceIds.Contains(x.Id),
                asNoTracking: true,
                cancellationToken: ct)).ToHashSet();

            var missingProvinceIds = provinceIds.Where(id => !existingProvinceIds.Contains(id)).ToList();
            if (missingProvinceIds.Count > 0)
            {
                return AppResponse<DigitalTransformationRevenueBatchResultDto>.Fail(
                    $"Tỉnh/Thành phố không tồn tại: {string.Join(", ", missingProvinceIds)}.",
                    statusCode: HttpStatusCode.BadRequest);
            }

            var minPeriod = request.Items.Min(x => x.PeriodStart);
            var maxPeriod = request.Items.Max(x => x.PeriodStart);

            var existingRows = await revenueRepository.GetAllAsync(
                predicate: x => provinceIds.Contains(x.ProvinceId)
                                && x.PeriodStart >= minPeriod
                                && x.PeriodStart <= maxPeriod,
                cancellationToken: ct);

            var existingMap = existingRows.ToDictionary(x => (x.ProvinceId, x.PeriodStart));

            var createdCount = 0;
            var updatedCount = 0;
            var deletedCount = 0;

            foreach (var item in request.Items)
            {
                var key = (item.ProvinceId, item.PeriodStart);
                existingMap.TryGetValue(key, out var existing);

                if (!item.Revenue.HasValue)
                {
                    if (existing != null)
                    {
                        revenueRepository.Remove(existing);
                        deletedCount++;
                    }
                    continue;
                }

                var notes = string.IsNullOrWhiteSpace(item.Notes) ? null : item.Notes.Trim();

                if (existing == null)
                {
                    revenueRepository.Add(new DigitalTransformationRevenue
                    {
                        ProvinceId = item.ProvinceId,
                        PeriodStart = item.PeriodStart,
                        Revenue = item.Revenue.Value,
                        Notes = notes
                    });
                    createdCount++;
                }
                else
                {
                    existing.Revenue = item.Revenue.Value;
                    existing.Notes = notes;
                    updatedCount++;
                }
            }

            await revenueRepository.SaveChangesAsync(ct);

            return AppResponse<DigitalTransformationRevenueBatchResultDto>.Success(
                new DigitalTransformationRevenueBatchResultDto
                {
                    CreatedCount = createdCount,
                    UpdatedCount = updatedCount,
                    DeletedCount = deletedCount
                },
                "Lưu hàng loạt doanh thu chuyển đổi số thành công.");
        }, cancellationToken: cancellationToken);
}
