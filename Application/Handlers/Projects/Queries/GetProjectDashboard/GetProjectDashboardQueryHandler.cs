using Application.Common.Constants;
using Application.Common.Extensions;
using Application.Common.Helpers;
using Application.Common.Models;
using Application.Handlers.Projects.DTOs;
using Application.Handlers.Projects.Services;
using Application.Interfaces.Repositories.Business;
using Application.Interfaces.Repositories.System;
using Application.Interfaces.Services;
using Domain.Entities.Business;
using Domain.Enums;
using MediatR;
namespace Application.Handlers.Projects.Queries.GetProjectDashboard;

public class GetProjectDashboardQueryHandler(
    IProjectRepository repository,
    IPartnerRepository partnerRepository,
    IVietnamProvinceRepository provinceRepository,
    IDateTimeService clock,
    ProjectSuggestedCostService suggestedCosts)
    : IRequestHandler<GetProjectDashboardQuery, AppResponse<ProjectDashboardResponse>>
{
    public async Task<AppResponse<ProjectDashboardResponse>> Handle(GetProjectDashboardQuery r, CancellationToken ct)
    {
        var today = DateOnly.FromDateTime(clock.SeaNow); var period = ResolvePeriod(r, today);
        var cutoff = period.ToDate.HasValue && period.ToDate < today ? period.ToDate.Value : today;
        var search = SearchNormalizer.BuildVietnameseTextSearchPredicate<Project>(r.Q, p => p.Code, p => p.Name);
        var predicate = search
            .AndAlso(ProjectReportingScope.InPeriod(period.FromDate, period.ToDate))
            .AndAlso(ProjectReportingScope.DashboardSegment(r.IsDigitalTransformation))
            .AndAlso(p =>
                (r.AllTime || p.StartDate.HasValue) &&
                (r.IndustryId == null || p.ProjectIndustries.Any(x => x.IndustryId == r.IndustryId && x.Industry.DeletedAt == null)) &&
                (r.CustomerPartnerId == null || p.CustomerPartnerId == r.CustomerPartnerId) &&
                (r.ProvinceId == null || (p.CustomerPartner != null && p.CustomerPartner.ProvinceId == r.ProvinceId)) &&
                (r.ManagerUserId == null || p.ManagerUserId == r.ManagerUserId) &&
                (r.SalesUserId == null || p.SalesAccounts.Any(x => x.UserId == r.SalesUserId)) &&
                (r.Currency == null || p.Currency == r.Currency));
        var projects = await repository.GetDashboardProjectsAsync(predicate, ct);
        var allIndustries = await repository.GetIndustryLookupsAsync(ct);
        var industryCounts = projects
            .SelectMany(p => p.ProjectIndustries.Where(x => x.Industry != null).Select(x => new { p.Id, x.IndustryId }))
            .GroupBy(x => x.IndustryId)
            .ToDictionary(g => g.Key, g => g.Select(x => x.Id).Distinct().Count());
        var months = Months(period, cutoff);
        var suggestedContext = await suggestedCosts.LoadContextAsync(cutoff, ct);
        var projectFinances = projects.ToDictionary(p => p.Id, p => ResolveDashboardFinance(p, period.FromDate, cutoff, suggestedContext.ResolveForProject(p, cutoff)));
        var financial = Financial(projects, projectFinances);
        var progress = Progress(projects, cutoff);
        List<ProjectProvinceRevenueDto>? provinceRevenueBreakdown = null;
        ProjectProvinceBreakdownTotalsDto? provinceBreakdownTotals = null;
        if (r.IsDigitalTransformation == true)
        {
            var dtCustomers = await partnerRepository.GetAllAsync(
                selector: p => new { CustomerId = p.Id, ProvinceId = p.Province!.Id, ProvinceName = p.Province.Name },
                predicate: ProjectReportingScope.DigitalTransformationProvinceCustomers(r.ProvinceId),
                asNoTracking: true,
                cancellationToken: ct);
            var featuredProvinces = await provinceRepository.GetAllAsync(
                selector: p => new { p.Id, p.Name },
                predicate: p => p.IsDigitalTransformationFeatured
                    && (!r.ProvinceId.HasValue || p.Id == r.ProvinceId.Value),
                asNoTracking: true,
                cancellationToken: ct);
            var visibleProvinces = dtCustomers
                .Select(p => (Id: p.ProvinceId, Name: p.ProvinceName))
                .Concat(featuredProvinces.Select(p => (p.Id, p.Name)))
                .DistinctBy(p => p.Id)
                .ToList();
            var visibleCustomerIds = dtCustomers.Select(p => p.CustomerId).ToHashSet();
            (provinceRevenueBreakdown, provinceBreakdownTotals) = GetProvinceRevenueBreakdown(
                projects, projectFinances, visibleProvinces, visibleCustomerIds, r.Currency ?? "VND");
        }
        var result = new ProjectDashboardResponse
        {
            PeriodInfo = new() { PeriodType = period.PeriodType, FromDate = period.FromDate, ToDate = period.ToDate, DisplayText = period.DisplayText },
            Summary = new()
            {
                TotalProjects = projects.Count,
                InProgressProjects = projects.Count(p => p.Status == "IN_PROGRESS"),
                CompletedProjects = projects.Count(p => p.Status == "ACCEPTED"),
                PlannedProjects = projects.Count(p => p.Status == "PLANNED"),
                OnHoldProjects = projects.Count(p => p.Status == "ON_HOLD"),
                CancelledProjects = projects.Count(p => p.Status == "CANCELLED"),
                DelayedProjects = projects.Count(p => p.ScheduleStatus == "DELAYED"),
                AverageProfitMarginPercent = financial.GrossMarginPercent
            },
            FinancialOverview = financial,
            ProvinceRevenueBreakdown = provinceRevenueBreakdown,
            ProvinceBreakdownTotals = provinceBreakdownTotals,
            IndustryRevenueBreakdown = r.IsDigitalTransformation == true
                ? GetIndustryRevenueBreakdown(projects, projectFinances, financial) : null,
            OverallProgress = progress,
            IndustryBreakdown = allIndustries
                .Select(ind =>
                {
                    var count = industryCounts.GetValueOrDefault(ind.Id);
                    return new ProjectIndustryBreakdownItemDto
                    {
                        IndustryId = ind.Id,
                        Code = ind.Code,
                        Name = ind.Name,
                        ProjectCount = count,
                        Percentage = projects.Count == 0 ? 0 : count * 100m / projects.Count
                    };
                })
                .OrderByDescending(x => x.ProjectCount)
                .ThenBy(x => x.Name, StringComparer.Ordinal)
                .ThenBy(x => x.IndustryId)
                .ToList(),
            CustomerBreakdown = projects.GroupBy(p => p.CustomerPartnerId).Select(g => new ProjectCustomerBreakdownItemDto
            {
                CustomerPartnerId = g.Key,
                Name = g.First().CustomerPartner?.Name ?? "",
                ProjectCount = g.Count(),
                Percentage = projects.Count == 0 ? 0 : g.Count() * 100m / projects.Count
            }).ToList()
        };
        var schedule = projects.GroupBy(p => p.ScheduleStatus).ToDictionary(g => g.Key, g => g.Count());
        var unassigned = projects.Count(p => !p.ProjectIndustries.Any(x => x.Industry != null));
        if (unassigned > 0) result.IndustryBreakdown.Add(new()
        {
            Code = "UNASSIGNED",
            Name = MessageConstants.ProjectDossier.Uncategorized,
            ProjectCount = unassigned,
            Percentage = unassigned * 100m / projects.Count
        });
        result.ScheduleHealth = new()
        {
            TotalProjects = projects.Count,
            OnTrackCount = schedule.GetValueOrDefault("ON_TRACK"),
            AtRiskCount = schedule.GetValueOrDefault("AT_RISK"),
            DelayedCount = schedule.GetValueOrDefault("DELAYED"),
            NotAssessedCount = schedule.GetValueOrDefault("NOT_ASSESSED"),
            Items = schedule.Select(g => new ProjectScheduleHealthItemDto { ScheduleStatus = g.Key, Count = g.Value, Percentage = projects.Count == 0 ? 0 : g.Value * 100m / projects.Count }).ToList()
        };
        if (projects.Count > 0)
        {
            result.ScheduleHealth.OnTrackPercent = result.ScheduleHealth.OnTrackCount * 100m / projects.Count;
            result.ScheduleHealth.AtRiskPercent = result.ScheduleHealth.AtRiskCount * 100m / projects.Count;
            result.ScheduleHealth.DelayedPercent = result.ScheduleHealth.DelayedCount * 100m / projects.Count;
            result.ScheduleHealth.NotAssessedPercent = result.ScheduleHealth.NotAssessedCount * 100m / projects.Count;
        }
        foreach (var month in months)
        {
            var end = new DateOnly(month.Year, month.Month, DateTime.DaysInMonth(month.Year, month.Month));
            var date = end > cutoff ? cutoff : end; var future = month > cutoff;
            var scope = projects.Where(p => ProjectReportingScope.Contains(p, period.FromDate ?? new DateOnly(month.Year, 1, 1), date)).ToList();
            ProjectFinance[] snapshots = future || financial.Currency == "MULTI"
                ? []
                : scope.Select(p => date == cutoff ? projectFinances[p.Id]
                    : ResolveDashboardFinance(p, period.FromDate, date, suggestedContext.ResolveForProject(p, date))).ToArray();
            decimal? revenue = snapshots.Length == 0
                ? null
                : snapshots.Sum(snapshot => snapshot.RecognizedRevenueCumulative ?? 0m);
            decimal? cost = snapshots.Length == 0
                ? null
                : snapshots.Sum(snapshot => snapshot.ActualCostCumulative ?? 0m);
            var pr = future ? null : Progress(scope, date);
            result.FinancialTrend.Add(new()
            {
                Label = $"T{month.Month}/{month.Year}",
                Year = month.Year,
                Month = month.Month,
                AsOfDate = future ? null : date,
                IsCumulative = true,
                Revenue = revenue,
                Cost = cost,
                Profit = revenue - cost
            });
            result.OverallProgress.MonthlyPoints.Add(new()
            {
                Label = $"T{month.Month}/{month.Year}",
                Year = month.Year,
                Month = month.Month,
                PlannedPercent = pr?.AveragePlannedProgressPercent,
                ActualPercent = pr?.AverageActualProgressPercent
            });
        }
        var tab = r.FeaturedTab ?? "ALL";
        var featured = projects.Where(p => tab switch { "IN_PROGRESS" => p.Status == "IN_PROGRESS", "ACCEPTED" or "COMPLETED" => p.Status == "ACCEPTED", "DELAYED" => p.ScheduleStatus == "DELAYED", _ => true });
        result.FeaturedProjects = new()
        {
            ActiveTab = tab,
            AllCount = projects.Count,
            InProgressCount = result.Summary.InProgressProjects,
            CompletedCount = result.Summary.CompletedProjects,
            DelayedCount = result.Summary.DelayedProjects,
            Items = featured.Select(p =>
            {
                var f = projectFinances[p.Id]; var profit = f.RecognizedRevenueCumulative - f.ActualCostCumulative;
                var pr = LatestProgress(p, cutoff);
                return new ProjectDashboardFeaturedItemDto
                {
                    Id = p.Id,
                    Code = p.Code,
                    Name = p.Name,
                    Status = p.Status,
                    ScheduleStatus = p.ScheduleStatus,
                    CustomerPartnerId = p.CustomerPartnerId,
                    CustomerName = p.CustomerPartner?.Name,
                    LogoFileId = p.LogoFileId,
                    CustomerLogoFileId = p.CustomerPartner?.LogoFileId,
                    ManagerUserId = p.ManagerUserId,
                    ManagerName = p.ManagerUser?.FullName,
                    Industries = p.ProjectIndustries.Where(x => x.Industry != null).Select(x => new ProjectIndustryResponse(x.IndustryId, x.Industry.Code, x.Industry.Name)).ToList(),
                    StartDate = p.StartDate,
                    PlannedEndDate = p.PlannedEndDate,
                    ActualEndDate = p.ActualEndDate,
                    ProgressPercent = pr?.ProgressPercent,
                    ContractValue = f.ContractRevenue,
                    RecognizedRevenue = f.RecognizedRevenueCumulative,
                    TotalCost = f.ActualCostCumulative,
                    Profit = profit,
                    ProfitMarginPercent = f.RecognizedRevenueCumulative > 0 ? profit / f.RecognizedRevenueCumulative * 100 : null,
                    Currency = p.Currency
                };
            }).OrderBy(x => !x.ContractValue.HasValue).ThenByDescending(x => x.ContractValue).ThenBy(x => x.Id).Take(r.FeaturedLimit).ToList()
        };
        return AppResponse<ProjectDashboardResponse>.Success(result);
    }

    private static ProjectFinance ResolveDashboardFinance(Project p, DateOnly? fromDate, DateOnly cutoff, ProjectSuggestedCost? suggestedCost = null)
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

    private static (List<ProjectProvinceRevenueDto> Rows, ProjectProvinceBreakdownTotalsDto Totals) GetProvinceRevenueBreakdown(
        List<Project> projects, IReadOnlyDictionary<ulong, ProjectFinance> projectFinances,
        IReadOnlyCollection<(ulong Id, string Name)> visibleProvinces, IReadOnlySet<ulong> visibleCustomerIds,
        string defaultCurrency)
    {
        var visibleProjects = projects
            .Where(project => project.CustomerPartner is { Province: not null } customer &&
                              visibleCustomerIds.Contains(customer.Id))
            .ToList();
        var totalsByCurrency = visibleProjects.GroupBy(project => project.Currency)
            .ToDictionary(group => group.Key,
                group => SumKnown(group.Select(project => projectFinances[project.Id].RecognizedRevenueCumulative)));
        if (totalsByCurrency.Count == 0)
            totalsByCurrency.Add(defaultCurrency, 0m);

        var rows = visibleProjects
            .GroupBy(project => project.CustomerPartner!.Province!.Id)
            .Select(provinceProjects =>
            {
                var byCurrency = provinceProjects.GroupBy(project => project.Currency)
                    .OrderBy(group => group.Key, StringComparer.Ordinal)
                    .Select(group =>
                    {
                        var revenue = SumKnown(group.Select(project => projectFinances[project.Id].RecognizedRevenueCumulative));
                        var total = totalsByCurrency[group.Key];
                        var percentage = revenue.HasValue && total > 0m
                            ? revenue.Value / total.Value * 100m : (decimal?)null;
                        return new ProjectProvinceCurrencyRevenueDto(group.Key, revenue, percentage);
                    }).ToList();

                var singleCurrency = totalsByCurrency.Count == 1 ? byCurrency[0] : null;
                var projectCount = provinceProjects.Count();
                var projectPercentage = Math.Round(projectCount * 100m / visibleProjects.Count, 1);
                return new ProjectProvinceRevenueDto(provinceProjects.Key, provinceProjects.First().CustomerPartner!.Province!.Name,
                    projectCount, projectPercentage, singleCurrency?.Revenue, singleCurrency?.Percentage, byCurrency);
            })
            .ToList();

        var existingProvinceIds = rows.Select(row => row.ProvinceId).ToHashSet();
        var singleCurrencyKey = totalsByCurrency.Count == 1 ? totalsByCurrency.Keys.First() : null;
        foreach (var (provinceId, provinceName) in visibleProvinces)
        {
            if (existingProvinceIds.Add(provinceId))
            {
                List<ProjectProvinceCurrencyRevenueDto> byCurrency = singleCurrencyKey != null
                    ? [new ProjectProvinceCurrencyRevenueDto(singleCurrencyKey, 0m, 0m)]
                    : [];
                rows.Add(new ProjectProvinceRevenueDto(
                    provinceId,
                    provinceName,
                    0,
                    0m,
                    singleCurrencyKey != null ? 0m : null,
                    singleCurrencyKey != null ? 0m : null,
                    byCurrency));
            }
        }

        var sortedRows = rows
            .OrderByDescending(row => row.Revenue)
            .ThenByDescending(row => row.ProjectCount)
            .ThenBy(row => row.ProvinceName, StringComparer.Ordinal)
            .ThenBy(row => row.ProvinceId)
            .ToList();
        var totals = new ProjectProvinceBreakdownTotalsDto(visibleProjects.Count, totalsByCurrency
            .OrderBy(entry => entry.Key, StringComparer.Ordinal)
            .Select(entry => new ProjectProvinceCurrencyTotalDto(entry.Key, entry.Value))
            .ToList());
        return (sortedRows, totals);
    }

    private static List<ProjectIndustryRevenueDto> GetIndustryRevenueBreakdown(List<Project> projects,
        IReadOnlyDictionary<ulong, ProjectFinance> projectFinances, ProjectPortfolioFinancialOverviewDto financial)
    {
        var totalsByCurrency = financial.ByCurrency.Count > 0
            ? financial.ByCurrency.ToDictionary(row => row.Currency, row => row.TotalRecognizedRevenue)
            : new Dictionary<string, decimal?> { [financial.Currency] = financial.TotalRecognizedRevenue };

        return projects
            .Select(project =>
            {
                var industry = project.ProjectIndustries.FirstOrDefault(x => x.Industry != null)?.Industry;
                return new
                {
                    Project = project,
                    IndustryId = (ulong?)industry?.Id,
                    Code = industry?.Code ?? "UNASSIGNED",
                    Name = industry?.Name ?? MessageConstants.ProjectDossier.Uncategorized
                };
            })
            .GroupBy(item => item.IndustryId)
            .Select(group =>
            {
                var first = group.First();
                var byCurrency = group.GroupBy(item => item.Project.Currency)
                    .OrderBy(c => c.Key, StringComparer.Ordinal)
                    .Select(c =>
                    {
                        var revenue = SumKnown(c.Select(item => projectFinances[item.Project.Id].RecognizedRevenueCumulative));
                        var total = totalsByCurrency[c.Key];
                        var percentage = revenue.HasValue && total > 0m
                            ? revenue.Value / total.Value * 100m : (decimal?)null;
                        return new ProjectProvinceCurrencyRevenueDto(c.Key, revenue, percentage);
                    }).ToList();

                var singleCurrency = totalsByCurrency.Count == 1 ? byCurrency[0] : null;
                return new ProjectIndustryRevenueDto(first.IndustryId, first.Code, first.Name,
                    group.Count(), singleCurrency?.Revenue, singleCurrency?.Percentage, byCurrency);
            })
            .OrderByDescending(row => row.IndustryId.HasValue)
            .ThenByDescending(row => row.Revenue)
            .ThenBy(row => row.Name, StringComparer.Ordinal)
            .ToList();
    }

    private static ProjectProgressHistory? LatestProgress(Project p, DateOnly date) => p.ProgressHistories.Where(x => x.ReportDate <= date)
        .OrderByDescending(x => x.ReportDate).ThenByDescending(x => x.RecordedAt).ThenByDescending(x => x.Id).FirstOrDefault();
    private static ProjectOverallProgressDto Progress(List<Project> projects, DateOnly date)
    {
        var rows = projects.Select(p => LatestProgress(p, date)).Where(x => x?.ProgressPercent != null && x.PlannedProgressPercent != null).ToList();
        var actual = rows.Count == 0 ? null : rows.Average(x => x!.ProgressPercent);
        var planned = rows.Count == 0 ? null : rows.Average(x => x!.PlannedProgressPercent);
        return new()
        {
            AverageActualProgressPercent = actual,
            AveragePlannedProgressPercent = planned,
            VariancePercent = actual - planned,
            ReportedProjectCount = rows.Count,
            TotalProjectCount = projects.Count
        };
    }
    private static ProjectPortfolioFinancialOverviewDto Financial(List<Project> projects,
        IReadOnlyDictionary<ulong, ProjectFinance> projectFinances)
    {
        var groups = projects.GroupBy(p => p.Currency).ToList();
        if (groups.Count > 1) return new()
        {
            Currency = "MULTI",
            LegacyFinancePhaseCount = projects.Sum(p => p.Phases.Count(ph => !ph.UsesReceiptFinance)),
            UnassignedPhaseCount = projects.Sum(p => p.Phases.Count(ph => !ph.ActualAcceptanceDate.HasValue)),
            ByCurrency = groups.Select(g => Financial(g.ToList(), projectFinances)).ToList(),
            MissingFinancialDataCount = projects.Count(p =>
            {
                var f = projectFinances[p.Id];
                return !f.RecognizedRevenueCumulative.HasValue || !f.ActualCostCumulative.HasValue;
            })
        };
        var rows = projects.Select(p => projectFinances[p.Id]).ToList();
        // Dự án chưa nhập tài chính/hợp đồng được bỏ qua (đếm ở MissingFinancialDataCount), không làm trống cả tổng.
        var revenue = SumKnown(rows.Select(f => f.RecognizedRevenueCumulative));
        var cost = SumKnown(rows.Select(f => f.ActualCostCumulative));
        var complete = rows.Where(f => f.RecognizedRevenueCumulative.HasValue && f.ActualCostCumulative.HasValue).ToList();
        var marginRevenue = complete.Sum(f => f.RecognizedRevenueCumulative!.Value); var marginProfit = complete.Sum(f => f.RecognizedRevenueCumulative!.Value - f.ActualCostCumulative!.Value);
        return new()
        {
            Currency = groups.FirstOrDefault()?.Key ?? "VND",
            LegacyFinancePhaseCount = projects.Sum(p => p.Phases.Count(ph => !ph.UsesReceiptFinance)),
            UnassignedPhaseCount = projects.Sum(p => p.Phases.Count(ph => !ph.ActualAcceptanceDate.HasValue)),
            TotalContractValue = SumKnown(rows.Select(f => f.ContractRevenue)),
            TotalRecognizedRevenue = revenue,
            TotalCost = cost,
            TotalBudgetCost = ProjectFinancials.SumComplete(rows.Select(f => f.BudgetCost)),
            GrossProfit = revenue - cost,
            GrossMarginPercent = marginRevenue > 0 ? marginProfit / marginRevenue * 100 : null,
            IsComplete = rows.Count > 0 && rows.All(f => f.RecognizedRevenueCumulative.HasValue && f.ActualCostCumulative.HasValue),
            MarginProjectCount = complete.Count,
            MissingMarginProjectCount = rows.Count - complete.Count,
            MissingFinancialDataCount = rows.Count - complete.Count
        };
    }
    /// <summary>Cộng các giá trị đã có; null khi không dự án nào có số.</summary>
    private static decimal? SumKnown(IEnumerable<decimal?> source)
    {
        var known = source.Where(x => x.HasValue).ToList();
        return known.Count > 0 ? known.Sum(x => x!.Value) : null;
    }
    private static List<DateOnly> Months(ResolvedPeriod period, DateOnly cutoff)
    {
        var first = period.FromDate ?? cutoff.AddMonths(-11); var last = period.ToDate ?? cutoff;
        var months = new List<DateOnly>(); var cur = new DateOnly(first.Year, first.Month, 1); var end = new DateOnly(last.Year, last.Month, 1);
        while (cur <= end) { months.Add(cur); cur = cur.AddMonths(1); }
        return months.TakeLast(24).ToList();
    }
    private static ResolvedPeriod ResolvePeriod(GetProjectDashboardQuery request, DateOnly today)
    {
        if (request.AllTime)
        {
            return new ResolvedPeriod("All", null, null, MessageConstants.ProjectDossier.AllTime);
        }

        var effectivePeriodType = request.PeriodType ?? (
            request.FromDate.HasValue || request.ToDate.HasValue ? DashboardPeriodType.Custom :
            request.SpecificDay.HasValue ? DashboardPeriodType.Day :
            request.Month.HasValue ? DashboardPeriodType.Month :
            request.Quarter.HasValue ? DashboardPeriodType.Quarter :
            DashboardPeriodType.Year
        );

        switch (effectivePeriodType)
        {
            case DashboardPeriodType.Day:
                {
                    var day = request.SpecificDay ?? request.FromDate ?? today;
                    return new ResolvedPeriod(nameof(DashboardPeriodType.Day), day, day, day.ToString("dd/MM/yyyy"));
                }

            case DashboardPeriodType.Month:
                {
                    int year = Math.Clamp(request.Year ?? request.ToDate?.Year ?? today.Year, 2000, 2100);
                    int month = Math.Clamp(request.Month ?? request.ToDate?.Month ?? today.Month, 1, 12);
                    var from = new DateOnly(year, month, 1);
                    var to = new DateOnly(year, month, DateTime.DaysInMonth(year, month));
                    return new ResolvedPeriod(nameof(DashboardPeriodType.Month), from, to, MessageConstants.ProjectDossier.MonthDisplay(month, year));
                }

            case DashboardPeriodType.Quarter:
                {
                    int year = Math.Clamp(request.Year ?? request.ToDate?.Year ?? today.Year, 2000, 2100);
                    int quarter = Math.Clamp(
                        request.Quarter ?? ((request.ToDate?.Month ?? today.Month) - 1) / 3 + 1,
                        1,
                        4);
                    int startMonth = (quarter - 1) * 3 + 1;
                    int endMonth = startMonth + 2;
                    var from = new DateOnly(year, startMonth, 1);
                    var to = new DateOnly(year, endMonth, DateTime.DaysInMonth(year, endMonth));
                    return new ResolvedPeriod(nameof(DashboardPeriodType.Quarter), from, to, MessageConstants.ProjectDossier.QuarterDisplay(quarter, year));
                }

            case DashboardPeriodType.Custom:
                {
                    var to = request.ToDate ?? today;
                    var from = request.FromDate ?? to.AddMonths(-6);
                    if (from > to)
                        (from, to) = (to, from);
                    return new ResolvedPeriod(
                        nameof(DashboardPeriodType.Custom),
                        from,
                        to,
                        $"{from:dd/MM/yyyy} - {to:dd/MM/yyyy}");
                }

            case DashboardPeriodType.Year:
            default:
                {
                    int year = Math.Clamp(request.Year ?? request.ToDate?.Year ?? today.Year, 2000, 2100);
                    var from = new DateOnly(year, 1, 1);
                    var to = new DateOnly(year, 12, 31);
                    return new ResolvedPeriod(nameof(DashboardPeriodType.Year), from, to, MessageConstants.ProjectDossier.YearDisplay(year));
                }
        }
    }


    private record ResolvedPeriod(string PeriodType, DateOnly? FromDate, DateOnly? ToDate, string DisplayText);
}
