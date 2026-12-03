using Application.Common.Extensions;
using Application.Common.Helpers;
using Application.Common.Models;
using Application.Handlers.DigitalTransformationRevenues.Common;
using Application.Handlers.DigitalTransformationRevenues.DTOs;
using Application.Interfaces.Repositories.Business;
using Domain.Entities.Business;
using MediatR;

namespace Application.Handlers.DigitalTransformationRevenues.Queries.GetDigitalTransformationRevenues;

public class GetDigitalTransformationRevenuesQueryHandler(
    IDigitalTransformationRevenueRepository revenueRepository)
    : IRequestHandler<GetDigitalTransformationRevenuesQuery, AppResponse<List<DigitalTransformationRevenueResponse>>>
{
    public async Task<AppResponse<List<DigitalTransformationRevenueResponse>>> Handle(
        GetDigitalTransformationRevenuesQuery request,
        CancellationToken cancellationToken)
    {
        var (resolvedFrom, resolvedTo) = PeriodFilterHelper.Resolve(
            request.From,
            request.To,
            request.Year,
            request.Quarter);

        var search = SearchNormalizer.BuildVietnameseTextSearchPredicate<DigitalTransformationRevenue>(
            request.Q,
            x => x.Province.Code,
            x => x.Province.Name,
            x => x.Notes);

        var items = await revenueRepository.GetAllAsync(
            selector: x => new DigitalTransformationRevenueResponse
            {
                Id = x.Id,
                ProvinceId = x.ProvinceId,
                ProvinceCode = x.Province.Code,
                ProvinceName = x.Province.Name,
                PeriodStart = x.PeriodStart,
                Revenue = x.Revenue,
                Notes = x.Notes,
                CreatedAt = x.CreatedAt,
                UpdatedAt = x.LastModifiedAt
            },
            predicate: search.AndAlso(x =>
                (!request.ProvinceId.HasValue || x.ProvinceId == request.ProvinceId.Value) &&
                (!resolvedFrom.HasValue || x.PeriodStart >= resolvedFrom.Value) &&
                (!resolvedTo.HasValue || x.PeriodStart <= resolvedTo.Value)),
            orderBy: q => q.OrderByDescending(x => x.PeriodStart)
                .ThenByDescending(x => x.Revenue)
                .ThenBy(x => x.Id),
            asNoTracking: true,
            cancellationToken: cancellationToken);

        return AppResponse<List<DigitalTransformationRevenueResponse>>.Success(items);
    }
}
