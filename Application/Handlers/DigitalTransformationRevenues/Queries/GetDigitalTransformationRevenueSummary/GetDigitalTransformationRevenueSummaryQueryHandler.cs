using Application.Common.Extensions;
using Application.Common.Models;
using Application.Handlers.DigitalTransformationRevenues.Common;
using Application.Handlers.DigitalTransformationRevenues.DTOs;
using Application.Handlers.Projects.Services;
using Application.Interfaces.Repositories.Business;
using Application.Interfaces.Services;
using Domain.Entities.Business;
using MediatR;

namespace Application.Handlers.DigitalTransformationRevenues.Queries.GetDigitalTransformationRevenueSummary;

public class GetDigitalTransformationRevenueSummaryQueryHandler(
    IProjectRepository projectRepository,
    IDateTimeService dateTimeService)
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

        var today = DateOnly.FromDateTime(dateTimeService.SeaNow);
        var cutoff = request.AsOfDate ?? resolvedTo ?? today;
        if (cutoff > today) cutoff = today;

        var periodPredicate = ProjectReportingScope.InPeriod(resolvedFrom, resolvedTo);
        var projects = await projectRepository.GetDashboardProjectsAsync(
            periodPredicate.AndAlso(p =>
                p.CustomerPartner != null &&
                p.CustomerPartner.DeletedAt == null &&
                p.CustomerPartner.IsDigitalTransformation &&
                p.CustomerPartner.ProvinceId != null &&
                (!request.ProvinceId.HasValue || p.CustomerPartner.ProvinceId == request.ProvinceId.Value) &&
                (request.Currency == null || p.Currency == request.Currency)),
            cancellationToken);

        var items = projects
            .Where(p => p.CustomerPartner?.Province != null)
            .Select(p => MapProjectItem(p, cutoff))
            .OrderByDescending(x => x.Revenue)
            .ThenByDescending(x => x.ContractValue)
            .ThenBy(x => x.Name)
            .ToList();

        var totalRevenue = items.Sum(x => x.Revenue);
        var totalContractValue = items.Sum(x => x.ContractValue);
        var totalCollectedAmount = items.Sum(x => x.CollectedAmount);
        var totalActualCost = items.Sum(x => x.ActualCost);

        var provinces = items
            .GroupBy(x => new
            {
                x.ProvinceId,
                x.ProvinceCode,
                x.ProvinceName,
                x.PartnerId,
                x.PartnerCode,
                x.PartnerName
            })
            .Select(g =>
            {
                var provinceRevenue = g.Sum(x => x.Revenue);
                return new DigitalTransformationProvinceSummaryDto
                {
                    ProvinceId = g.Key.ProvinceId,
                    ProvinceCode = g.Key.ProvinceCode,
                    ProvinceName = g.Key.ProvinceName,
                    PartnerId = g.Key.PartnerId,
                    PartnerCode = g.Key.PartnerCode,
                    PartnerName = g.Key.PartnerName,
                    Revenue = provinceRevenue,
                    ContractValue = g.Sum(x => x.ContractValue),
                    CollectedAmount = g.Sum(x => x.CollectedAmount),
                    ActualCost = g.Sum(x => x.ActualCost),
                    Percentage = totalRevenue > 0m
                        ? Math.Round(provinceRevenue / totalRevenue * 100m, 1)
                        : 0m,
                    ProjectCount = g.Count(),
                    Projects = g.ToList()
                };
            })
            .OrderByDescending(x => x.Revenue)
            .ThenByDescending(x => x.ContractValue)
            .ThenBy(x => x.ProvinceName)
            .ToList();

        return AppResponse<DigitalTransformationRevenueSummaryResponse>.Success(
            new DigitalTransformationRevenueSummaryResponse
            {
                From = resolvedFrom,
                To = resolvedTo,
                CutoffDate = cutoff,
                TotalRevenue = totalRevenue,
                TotalContractValue = totalContractValue,
                TotalCollectedAmount = totalCollectedAmount,
                TotalActualCost = totalActualCost,
                ProvinceCount = provinces.Count,
                ProjectCount = items.Count,
                Provinces = provinces
            });
    }

    internal static DigitalTransformationProjectItemDto MapProjectItem(Project p, DateOnly cutoff)
    {
        var finance = ProjectFinancials.Project(p, cutoff);
        var contractTerms = p.Contract == null ? null : ProjectContractTerms.Resolve(p.Contract, cutoff);
        var progress = p.ProgressHistories
            .Where(h => h.ReportDate <= cutoff)
            .OrderByDescending(h => h.ReportDate)
            .ThenByDescending(h => h.RecordedAt)
            .ThenByDescending(h => h.Id)
            .FirstOrDefault();

        var partner = p.CustomerPartner!;
        var province = partner.Province!;

        return new DigitalTransformationProjectItemDto
        {
            Id = p.Id,
            Code = p.Code,
            Name = p.Name,
            ProvinceId = province.Id,
            ProvinceCode = province.Code,
            ProvinceName = province.Name,
            PartnerId = partner.Id,
            PartnerCode = partner.Code,
            PartnerName = partner.Name,
            Status = p.Status,
            ScheduleStatus = p.ScheduleStatus,
            ProgressPercent = progress?.ProgressPercent ?? p.ProgressPercent,
            Currency = p.Currency,
            ContractValue = contractTerms?.ContractValue ?? 0m,
            Revenue = finance?.RecognizedRevenueCumulative ?? 0m,
            CollectedAmount = finance?.ReceivedAmountCumulative ?? 0m,
            ActualCost = finance?.ActualCostCumulative ?? 0m,
            StartDate = p.StartDate,
            PlannedEndDate = p.PlannedEndDate,
            ActualEndDate = p.ActualEndDate,
            CreatedAt = p.CreatedAt,
            UpdatedAt = p.LastModifiedAt
        };
    }
}
