using Application.Common.Extensions;
using Application.Common.Models;
using Application.Handlers.DigitalTransformationRevenues.Common;
using Application.Handlers.DigitalTransformationRevenues.DTOs;
using Application.Handlers.Projects.Services;
using Application.Interfaces.Repositories.Business;
using Application.Interfaces.Repositories.System;
using Application.Interfaces.Services;
using Domain.Entities.Business;
using MediatR;

namespace Application.Handlers.DigitalTransformationRevenues.Queries.GetDigitalTransformationRevenueSummary;

public class GetDigitalTransformationRevenueSummaryQueryHandler(
    IProjectRepository projectRepository,
    IPartnerRepository partnerRepository,
    IVietnamProvinceRepository provinceRepository,
    IDateTimeService dateTimeService,
    ProjectSuggestedCostService suggestedCosts)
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
            periodPredicate
                .AndAlso(ProjectReportingScope.DashboardSegment(true))
                .AndAlso(p =>
                    (!request.ProvinceId.HasValue || p.CustomerPartner!.ProvinceId == request.ProvinceId.Value) &&
                    (request.Currency == null || p.Currency == request.Currency)),
            cancellationToken);

        var eligibleProjects = projects
            .Where(p => p.CustomerPartner?.Province != null)
            .ToList();

        var suggestedContext = await suggestedCosts.LoadContextAsync(cutoff, cancellationToken);
        var projectFinances = eligibleProjects.ToDictionary(p => p.Id, p => ResolvePeriodFinance(p, resolvedFrom, cutoff, suggestedContext.ResolveForProject(p, cutoff)));

        var items = eligibleProjects
            .Select(p => MapProjectItem(p, cutoff, resolvedFrom, projectFinances[p.Id]))
            .OrderByDescending(x => x.Revenue)
            .ThenByDescending(x => x.ContractValue)
            .ThenBy(x => x.Name)
            .ToList();

        var totalRevenue = items.Sum(x => x.Revenue);
        var totalContractValue = items.Sum(x => x.ContractValue);
        var totalCollectedAmount = items.Sum(x => x.CollectedAmount);
        var totalActualCost = items.Sum(x => x.ActualCost);

        var dtCustomers = await partnerRepository.GetAllAsync(
            selector: p => new
            {
                PartnerId = p.Id,
                PartnerCode = p.Code,
                PartnerName = p.Name,
                ProvinceId = p.Province!.Id,
                ProvinceCode = p.Province.Code,
                ProvinceName = p.Province.Name
            },
            predicate: ProjectReportingScope.DigitalTransformationProvinceCustomers(request.ProvinceId),
            asNoTracking: true,
            cancellationToken: cancellationToken);
        var visibleCustomerIds = dtCustomers.Select(customer => customer.PartnerId).ToHashSet();

        var visibleProvinceItems = items
            .Where(item => visibleCustomerIds.Contains(item.PartnerId))
            .ToList();
        var visibleProvinceTotalRevenue = visibleProvinceItems.Sum(x => x.Revenue);

        var provinces = visibleProvinceItems
            .GroupBy(x => x.ProvinceId)
            .Select(g =>
            {
                var firstProject = g.First();
                var hasSinglePartner = g.All(x => x.PartnerId == firstProject.PartnerId);
                var provinceRevenue = g.Sum(x => x.Revenue);
                return new DigitalTransformationProvinceSummaryDto
                {
                    ProvinceId = g.Key,
                    ProvinceCode = firstProject.ProvinceCode,
                    ProvinceName = firstProject.ProvinceName,
                    PartnerId = hasSinglePartner ? firstProject.PartnerId : null,
                    PartnerCode = hasSinglePartner ? firstProject.PartnerCode : null,
                    PartnerName = hasSinglePartner ? firstProject.PartnerName : null,
                    Revenue = provinceRevenue,
                    ContractValue = g.Sum(x => x.ContractValue),
                    CollectedAmount = g.Sum(x => x.CollectedAmount),
                    ActualCost = g.Sum(x => x.ActualCost),
                    Percentage = visibleProvinceTotalRevenue > 0m
                        ? Math.Round(provinceRevenue / visibleProvinceTotalRevenue * 100m, 1)
                        : 0m,
                    ProjectCount = g.Count(),
                    Projects = g.ToList()
                };
            })
            .ToList();

        var existingProvinceIds = provinces.Select(p => p.ProvinceId).ToHashSet();
        foreach (var group in dtCustomers.GroupBy(c => c.ProvinceId))
        {
            if (existingProvinceIds.Add(group.Key))
            {
                var firstCustomer = group.First();
                var hasSinglePartner = group.Count() == 1;
                provinces.Add(new DigitalTransformationProvinceSummaryDto
                {
                    ProvinceId = firstCustomer.ProvinceId,
                    ProvinceCode = firstCustomer.ProvinceCode,
                    ProvinceName = firstCustomer.ProvinceName,
                    PartnerId = hasSinglePartner ? firstCustomer.PartnerId : null,
                    PartnerCode = hasSinglePartner ? firstCustomer.PartnerCode : null,
                    PartnerName = hasSinglePartner ? firstCustomer.PartnerName : null,
                    Revenue = 0m,
                    ContractValue = 0m,
                    CollectedAmount = 0m,
                    ActualCost = 0m,
                    Percentage = 0m,
                    ProjectCount = 0,
                    Projects = []
                });
            }
        }

        var featuredProvinces = await provinceRepository.GetAllAsync(
            predicate: p => p.IsDigitalTransformationFeatured &&
                            (!request.ProvinceId.HasValue || p.Id == request.ProvinceId.Value),
            asNoTracking: true,
            cancellationToken: cancellationToken);

        foreach (var province in featuredProvinces)
        {
            if (existingProvinceIds.Add(province.Id))
            {
                provinces.Add(new DigitalTransformationProvinceSummaryDto
                {
                    ProvinceId = province.Id,
                    ProvinceCode = province.Code,
                    ProvinceName = province.Name,
                    Revenue = 0m,
                    ContractValue = 0m,
                    CollectedAmount = 0m,
                    ActualCost = 0m,
                    Percentage = 0m,
                    ProjectCount = 0,
                    Projects = []
                });
            }
        }

        provinces = provinces
            .OrderByDescending(x => x.Revenue)
            .ThenByDescending(x => x.ContractValue)
            .ThenBy(x => x.ProvinceName, StringComparer.Ordinal)
            .ToList();

        var financialTrend = BuildFinancialTrend(
            eligibleProjects,
            projectFinances,
            resolvedFrom,
            resolvedTo,
            cutoff);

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
                Provinces = provinces,
                FinancialTrend = financialTrend
            });
    }

    internal static ProjectFinance ResolvePeriodFinance(
        Project p,
        DateOnly? fromDate,
        DateOnly cutoff,
        ProjectSuggestedCost? suggestedCost = null)
    {
        var asOf = ProjectFinancials.Project(p, cutoff, suggestedCost);
        if (!fromDate.HasValue)
            return asOf;

        if (fromDate.Value > cutoff)
        {
            asOf.RecognizedRevenueCumulative = null;
            asOf.ReceivedAmountCumulative = null;
            return asOf;
        }

        var inPeriod = ProjectFinancials.ProjectForPeriod(p, fromDate.Value, cutoff);
        asOf.RecognizedRevenueCumulative = inPeriod.RecognizedRevenueCumulative;
        asOf.ReceivedAmountCumulative = inPeriod.ReceivedAmountCumulative;
        return asOf;
    }

    internal static DigitalTransformationProjectItemDto MapProjectItem(
        Project p,
        DateOnly cutoff,
        DateOnly? fromDate = null,
        ProjectFinance? precomputedFinance = null,
        ProjectSuggestedCost? suggestedCost = null)
    {
        var finance = precomputedFinance ?? ResolvePeriodFinance(p, fromDate, cutoff, suggestedCost);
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

    private static List<DigitalTransformationFinancialTrendPointDto> BuildFinancialTrend(
        List<Project> projects,
        Dictionary<ulong, ProjectFinance> projectFinances,
        DateOnly? resolvedFrom,
        DateOnly? resolvedTo,
        DateOnly cutoff)
    {
        var months = ResolveTrendMonths(resolvedFrom, resolvedTo, cutoff);
        var revenueByMonth = new Dictionary<(int Year, int Month), decimal>();
        var costByMonth = new Dictionary<(int Year, int Month), decimal>();
        var monthsWithData = new HashSet<(int Year, int Month)>();

        foreach (var project in projects)
        {
            var projectFinance = projectFinances[project.Id];
            var includeRevenue = projectFinance.RecognizedRevenueCumulative.HasValue;
            var includeCost = projectFinance.ActualCostCumulative.HasValue;
            if (!includeRevenue && !includeCost)
                continue;

            if (includeCost && ProjectFinancials.Commission(project, cutoff) is { } commission)
            {
                var paidOn = ProjectFinancials.CommissionDate(project)!.Value;
                var paidMonth = (paidOn.Year, paidOn.Month);
                costByMonth[paidMonth] = costByMonth.GetValueOrDefault(paidMonth) + commission;
                monthsWithData.Add(paidMonth);
            }

            foreach (var phase in project.Phases)
            {
                if (includeRevenue && ProjectFinancials.AcceptedPhaseRevenue(phase, cutoff, resolvedFrom) is { } phaseRevenue)
                {
                    var acceptedDate = phase.ActualAcceptanceDate!.Value;
                    var key = (acceptedDate.Year, acceptedDate.Month);
                    revenueByMonth[key] = revenueByMonth.GetValueOrDefault(key, 0m) + phaseRevenue;
                    monthsWithData.Add(key);
                }

                var phaseFinance = ProjectFinancials.Phase(phase, cutoff);
                if (phaseFinance == null || phaseFinance.Currency != project.Currency)
                    continue;

                if (includeCost && ProjectFinancials.Participates(phase, cutoff))
                {
                    AccumulateMetric(
                        phase,
                        phaseFinance,
                        nameof(ProjectPhaseFinance.ActualCostCumulative),
                        phaseFinance.ActualCostCumulative,
                        cutoff,
                        resolvedFrom,
                        costByMonth,
                        monthsWithData);
                }
            }
        }

        var trend = new List<DigitalTransformationFinancialTrendPointDto>(months.Count);
        foreach (var monthStart in months)
        {
            var monthEnd = new DateOnly(
                monthStart.Year,
                monthStart.Month,
                DateTime.DaysInMonth(monthStart.Year, monthStart.Month));

            if (monthStart > cutoff)
            {
                trend.Add(new DigitalTransformationFinancialTrendPointDto
                {
                    Label = $"T{monthStart.Month}/{monthStart.Year}",
                    Year = monthStart.Year,
                    Month = monthStart.Month,
                    Revenue = null,
                    Cost = null,
                    Profit = null
                });
                continue;
            }

            var key = (monthStart.Year, monthStart.Month);
            var hasData = monthsWithData.Contains(key);
            if (monthEnd > cutoff && !hasData)
            {
                trend.Add(new DigitalTransformationFinancialTrendPointDto
                {
                    Label = $"T{monthStart.Month}/{monthStart.Year}",
                    Year = monthStart.Year,
                    Month = monthStart.Month,
                    Revenue = null,
                    Cost = null,
                    Profit = null
                });
                continue;
            }

            var revenue = revenueByMonth.GetValueOrDefault(key, 0m);
            var cost = costByMonth.GetValueOrDefault(key, 0m);
            trend.Add(new DigitalTransformationFinancialTrendPointDto
            {
                Label = $"T{monthStart.Month}/{monthStart.Year}",
                Year = monthStart.Year,
                Month = monthStart.Month,
                Revenue = revenue,
                Cost = cost,
                Profit = revenue - cost
            });
        }

        return trend;
    }

    private static void AccumulateMetric(
        ProjectPhase phase,
        ProjectPhaseFinance phaseFinance,
        string metricName,
        decimal? value,
        DateOnly cutoff,
        DateOnly? resolvedFrom,
        Dictionary<(int Year, int Month), decimal> target,
        HashSet<(int Year, int Month)> monthsWithData)
    {
        if (!value.HasValue)
            return;

        if (phase.IsGeneralFinance && !phase.Finances.Any(f => f.ChangedFields.Contains(metricName)))
            return;

        var attributionDate = metricName == nameof(ProjectPhaseFinance.RecognizedRevenueCumulative)
            ? phase.ActualAcceptanceDate
            : ResolveMetricDate(phase, phaseFinance, metricName, cutoff);
        if (attributionDate is not { } date || date > cutoff)
            return;
        if (resolvedFrom.HasValue && date < resolvedFrom.Value)
            return;

        var key = (date.Year, date.Month);
        target[key] = target.GetValueOrDefault(key, 0m) + value.Value;
        monthsWithData.Add(key);
    }

    private static DateOnly ResolveMetricDate(
        ProjectPhase phase,
        ProjectPhaseFinance phaseFinance,
        string metricName,
        DateOnly cutoff)
    {
        if (phase.ActualEndDate.HasValue && phase.ActualEndDate.Value <= cutoff)
            return phase.ActualEndDate.Value;

        var latestMetricRow = phase.Finances
            .Where(f => !ProjectPhaseMonthlyCash.IsMonthly(f) &&
                        f.ReportDate <= cutoff &&
                        f.ChangedFields.Contains(metricName))
            .OrderByDescending(f => f.ReportDate)
            .ThenByDescending(f => f.RecordedAt)
            .ThenByDescending(f => f.Id)
            .FirstOrDefault();

        if (latestMetricRow != null)
            return latestMetricRow.ReportDate;

        return phaseFinance.ReportDate <= cutoff ? phaseFinance.ReportDate : cutoff;
    }

    private static List<DateOnly> ResolveTrendMonths(
        DateOnly? resolvedFrom,
        DateOnly? resolvedTo,
        DateOnly cutoff)
    {
        var lastDate = resolvedTo ?? cutoff;
        var firstDate = resolvedFrom ?? lastDate.AddMonths(-11);
        if (firstDate > lastDate)
            firstDate = lastDate;

        var cur = new DateOnly(firstDate.Year, firstDate.Month, 1);
        var end = new DateOnly(lastDate.Year, lastDate.Month, 1);
        var months = new List<DateOnly>();
        while (cur <= end)
        {
            months.Add(cur);
            cur = cur.AddMonths(1);
        }

        return months.Count > 24 ? months.TakeLast(24).ToList() : months;
    }
}
