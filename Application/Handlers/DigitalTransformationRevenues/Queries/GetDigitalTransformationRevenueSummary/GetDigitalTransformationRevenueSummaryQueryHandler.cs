using Application.Common.Models;
using Application.Handlers.DigitalTransformationRevenues.Common;
using Application.Handlers.DigitalTransformationRevenues.DTOs;
using Application.Interfaces.Repositories.Business;
using MediatR;

namespace Application.Handlers.DigitalTransformationRevenues.Queries.GetDigitalTransformationRevenueSummary;

public class GetDigitalTransformationRevenueSummaryQueryHandler(
    IDigitalTransformationRevenueRepository revenueRepository)
    : IRequestHandler<GetDigitalTransformationRevenueSummaryQuery, AppResponse<DigitalTransformationRevenueSummaryResponse>>
{
    public async Task<AppResponse<DigitalTransformationRevenueSummaryResponse>> Handle(
        GetDigitalTransformationRevenueSummaryQuery request,
        CancellationToken cancellationToken)
    {
        var (resolvedFrom, resolvedTo) = PeriodFilterHelper.Resolve(
            request.From,
            request.To,
            request.Year,
            request.Quarter);

        var rows = await revenueRepository.GetAllAsync(
            selector: x => new
            {
                x.ProvinceId,
                ProvinceCode = x.Province.Code,
                ProvinceName = x.Province.Name,
                x.Revenue
            },
            predicate: x =>
                (!resolvedFrom.HasValue || x.PeriodStart >= resolvedFrom.Value) &&
                (!resolvedTo.HasValue || x.PeriodStart <= resolvedTo.Value),
            asNoTracking: true,
            cancellationToken: cancellationToken);

        var totalRevenue = rows.Sum(r => r.Revenue);

        var provinces = rows
            .GroupBy(r => new { r.ProvinceId, r.ProvinceCode, r.ProvinceName })
            .Select(g =>
            {
                var provinceRevenue = g.Sum(x => x.Revenue);
                return new DigitalTransformationProvinceSummaryDto
                {
                    ProvinceId = g.Key.ProvinceId,
                    ProvinceCode = g.Key.ProvinceCode,
                    ProvinceName = g.Key.ProvinceName,
                    Revenue = provinceRevenue,
                    Percentage = totalRevenue > 0m
                        ? Math.Round(provinceRevenue / totalRevenue * 100m, 1)
                        : 0m,
                    MonthCount = g.Count()
                };
            })
            .OrderByDescending(p => p.Revenue)
            .ThenBy(p => p.ProvinceName)
            .ToList();

        return AppResponse<DigitalTransformationRevenueSummaryResponse>.Success(
            new DigitalTransformationRevenueSummaryResponse
            {
                From = resolvedFrom,
                To = resolvedTo,
                TotalRevenue = totalRevenue,
                ProvinceCount = provinces.Count,
                Provinces = provinces
            });
    }
}
