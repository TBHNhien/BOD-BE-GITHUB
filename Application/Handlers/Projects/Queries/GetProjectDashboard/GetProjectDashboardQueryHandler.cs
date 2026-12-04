using Application.Common.Constants;
using System.Linq.Expressions;
using Application.Common.Extensions;
using Application.Common.Helpers;
using Application.Common.Models;
using Application.Handlers.Projects.DTOs;
using Application.Interfaces.Repositories.Business;
using Application.Interfaces.Services;
using Domain.Entities.Business;
using Domain.Enums;
using MediatR;

namespace Application.Handlers.Projects.Queries.GetProjectDashboard;

public class GetProjectDashboardQueryHandler(
    IProjectRepository projectRepository,
    IDateTimeService clock)
    : IRequestHandler<GetProjectDashboardQuery, AppResponse<ProjectDashboardResponse>>
{
    public async Task<AppResponse<ProjectDashboardResponse>> Handle(
        GetProjectDashboardQuery request,
        CancellationToken cancellationToken)
    {
        var today = DateOnly.FromDateTime(clock.SeaNow);
        var period = ResolvePeriod(request, today);
        var predicate = BuildPredicate(request, period);

        var projects = await projectRepository.GetDashboardProjectsAsync(predicate, cancellationToken);
        var nonCancelled = projects
            .Where(p => !string.Equals(p.Status, nameof(ProjectStatus.CANCELLED), StringComparison.Ordinal))
            .ToList();

        var latestFinanceByProject = projects.ToDictionary(
            p => p.Id,
            p => GetLatestFinance(p.Finances));

        var financialOverview = BuildFinancialOverview(nonCancelled, latestFinanceByProject);
        var summary = BuildSummary(projects, financialOverview.GrossMarginPercent);
        var industryBreakdown = BuildIndustryBreakdown(projects);

        var targetMonths = BuildTargetMonths(period, nonCancelled, today);
        var overallProgress = BuildOverallProgress(nonCancelled, targetMonths, period, today);
        var financialTrend = BuildFinancialTrend(nonCancelled, targetMonths, latestFinanceByProject, today);
        var scheduleHealth = BuildScheduleHealth(projects);
        var featuredProjects = BuildFeaturedProjects(projects, latestFinanceByProject, request);

        return AppResponse<ProjectDashboardResponse>.Success(new ProjectDashboardResponse
        {
            PeriodInfo = new ProjectDashboardPeriodInfoDto
            {
                PeriodType = period.PeriodType,
                FromDate = period.FromDate,
                ToDate = period.ToDate,
                DisplayText = period.DisplayText
            },
            Summary = summary,
            IndustryBreakdown = industryBreakdown,
            CustomerBreakdown = BuildCustomerBreakdown(projects),
            OverallProgress = overallProgress,
            FinancialOverview = financialOverview,
            FinancialTrend = financialTrend,
            ScheduleHealth = scheduleHealth,
            FeaturedProjects = featuredProjects
        });
    }

    private static Expression<Func<Project, bool>> BuildPredicate(
        GetProjectDashboardQuery request,
        ResolvedPeriod period)
    {
        var search = SearchNormalizer.BuildVietnameseTextSearchPredicate<Project>(request.Q, p => p.Code, p => p.Name);
        var fromDate = period.FromDate;
        var toDate = period.ToDate;
        var industryId = request.IndustryId;
        var customerPartnerId = request.CustomerPartnerId;
        var managerUserId = request.ManagerUserId;
        var currency = request.Currency;

        return search.AndAlso(p =>
            (fromDate == null || p.StartDate >= fromDate) &&
            (toDate == null || p.StartDate <= toDate) &&
            (industryId == null || p.ProjectIndustries.Any(link => link.IndustryId == industryId && link.Industry.DeletedAt == null)) &&
            (customerPartnerId == null || p.CustomerPartnerId == customerPartnerId) &&
            (managerUserId == null || p.ManagerUserId == managerUserId) &&
            (string.IsNullOrEmpty(currency) || p.Contract != null && p.Contract.Currency == currency));
    }

    private static ProjectDashboardSummaryDto BuildSummary(
        List<ProjectDashboardSourceItem> projects,
        decimal? grossMarginPercent)
    {
        int inProgress = 0;
        int completed = 0;
        int delayed = 0;
        int planned = 0;
        int onHold = 0;
        int cancelled = 0;

        foreach (var project in projects)
        {
            switch (project.Status)
            {
                case nameof(ProjectStatus.IN_PROGRESS):
                    inProgress++;
                    break;
                case nameof(ProjectStatus.ACCEPTED):
                    completed++;
                    break;
                case nameof(ProjectStatus.PLANNED):
                    planned++;
                    break;
                case nameof(ProjectStatus.ON_HOLD):
                    onHold++;
                    break;
                case nameof(ProjectStatus.CANCELLED):
                    cancelled++;
                    break;
            }

            if (!string.Equals(project.Status, nameof(ProjectStatus.CANCELLED), StringComparison.Ordinal) &&
                string.Equals(project.ScheduleStatus, nameof(ScheduleStatus.DELAYED), StringComparison.Ordinal))
            {
                delayed++;
            }
        }

        return new ProjectDashboardSummaryDto
        {
            TotalProjects = projects.Count,
            InProgressProjects = inProgress,
            CompletedProjects = completed,
            DelayedProjects = delayed,
            PlannedProjects = planned,
            OnHoldProjects = onHold,
            CancelledProjects = cancelled,
            AverageProfitMarginPercent = grossMarginPercent
        };
    }

    private static List<ProjectIndustryBreakdownItemDto> BuildIndustryBreakdown(
        List<ProjectDashboardSourceItem> projects)
    {
        if (projects.Count == 0)
            return [];

        var counts = new Dictionary<ulong, (string Code, string Name, int Count)>();
        int unassignedCount = 0;

        foreach (var project in projects)
        {
            if (project.Industries.Count == 0)
            {
                unassignedCount++;
                continue;
            }

            foreach (var industry in project.Industries)
            {
                if (counts.TryGetValue(industry.Id, out var current))
                {
                    counts[industry.Id] = (current.Code, current.Name, current.Count + 1);
                }
                else
                {
                    counts[industry.Id] = (industry.Code, industry.Name, 1);
                }
            }
        }

        int totalAssignments = counts.Values.Sum(x => x.Count) + unassignedCount;
        if (totalAssignments == 0)
            return [];

        var result = counts
            .Select(kvp => new ProjectIndustryBreakdownItemDto
            {
                IndustryId = kvp.Key,
                Code = kvp.Value.Code,
                Name = kvp.Value.Name,
                ProjectCount = kvp.Value.Count,
                Percentage = RoundPercent(kvp.Value.Count, totalAssignments)
            })
            .OrderByDescending(x => x.ProjectCount)
            .ThenBy(x => x.Name, StringComparer.OrdinalIgnoreCase)
            .ToList();

        if (unassignedCount > 0)
        {
            result.Add(new ProjectIndustryBreakdownItemDto
            {
                IndustryId = null,
                Code = "UNASSIGNED",
                Name = MessageConstants.ProjectDossier.Uncategorized,
                ProjectCount = unassignedCount,
                Percentage = RoundPercent(unassignedCount, totalAssignments)
            });
        }

        return result;
    }

    /// <summary>Mỗi dự án có đúng một khách hàng chính (hoặc chưa có), nên tổng các nhóm = tổng dự án.</summary>
    private static List<ProjectCustomerBreakdownItemDto> BuildCustomerBreakdown(
        List<ProjectDashboardSourceItem> projects)
    {
        if (projects.Count == 0)
            return [];

        return projects
            .GroupBy(p => p.CustomerPartnerId)
            .Select(g => new ProjectCustomerBreakdownItemDto
            {
                CustomerPartnerId = g.Key,
                Name = g.Key == null ? string.Empty : g.First().CustomerName ?? string.Empty,
                ProjectCount = g.Count(),
                Percentage = RoundPercent(g.Count(), projects.Count)
            })
            // Nhóm "chưa có khách hàng" luôn ở cuối.
            .OrderBy(x => x.CustomerPartnerId == null)
            .ThenByDescending(x => x.ProjectCount)
            .ThenBy(x => x.Name, StringComparer.OrdinalIgnoreCase)
            .ToList();
    }

    private static ProjectOverallProgressDto BuildOverallProgress(
        List<ProjectDashboardSourceItem> nonCancelledProjects,
        List<(int Year, int Month)> targetMonths,
        ResolvedPeriod period,
        DateOnly today)
    {
        if (nonCancelledProjects.Count == 0)
        {
            return new ProjectOverallProgressDto
            {
                MonthlyPoints = targetMonths.Select(m => new ProjectProgressTrendPointDto
                {
                    Label = FormatMonthLabel(m.Year, m.Month, targetMonths),
                    Year = m.Year,
                    Month = m.Month
                }).ToList()
            };
        }

        var referenceDate = period.ToDate.HasValue && period.ToDate.Value < today
            ? period.ToDate.Value
            : today;

        var avgActual = Math.Round(
            nonCancelledProjects.Average(p => p.ProgressPercent),
            1,
            MidpointRounding.AwayFromZero);

        var avgPlanned = Math.Round(
            nonCancelledProjects.Average(p => CalculatePlannedProgress(p, referenceDate)),
            1,
            MidpointRounding.AwayFromZero);

        var variance = Math.Round(avgActual - avgPlanned, 1, MidpointRounding.AwayFromZero);

        var points = new List<ProjectProgressTrendPointDto>(targetMonths.Count);
        foreach (var (year, month) in targetMonths)
        {
            var monthEnd = new DateOnly(year, month, DateTime.DaysInMonth(year, month));
            var monthEndUtc = new DateTime(year, month, monthEnd.Day, 23, 59, 59, DateTimeKind.Utc).AddHours(-7);

            var activeProjects = nonCancelledProjects
                .Where(p => p.StartDate <= monthEnd)
                .ToList();

            if (activeProjects.Count == 0)
            {
                points.Add(new ProjectProgressTrendPointDto
                {
                    Label = FormatMonthLabel(year, month, targetMonths),
                    Year = year,
                    Month = month,
                    PlannedPercent = 0m,
                    ActualPercent = 0m
                });
                continue;
            }

            var monthPlanned = Math.Round(
                activeProjects.Average(p => CalculatePlannedProgress(p, monthEnd)),
                1,
                MidpointRounding.AwayFromZero);

            var monthActual = Math.Round(
                activeProjects.Average(p => GetActualProgressAsOf(p, monthEnd, monthEndUtc, today)),
                1,
                MidpointRounding.AwayFromZero);

            points.Add(new ProjectProgressTrendPointDto
            {
                Label = FormatMonthLabel(year, month, targetMonths),
                Year = year,
                Month = month,
                PlannedPercent = monthPlanned,
                ActualPercent = monthActual
            });
        }

        return new ProjectOverallProgressDto
        {
            AverageActualProgressPercent = avgActual,
            AveragePlannedProgressPercent = avgPlanned,
            VariancePercent = variance,
            MonthlyPoints = points
        };
    }

    private static ProjectPortfolioFinancialOverviewDto BuildFinancialOverview(
        List<ProjectDashboardSourceItem> projects,
        Dictionary<ulong, ProjectDashboardFinanceSnapshot?> latest)
    {
        var metrics = projects.Select(p => ComputeProjectFinancials(p, latest.GetValueOrDefault(p.Id))).ToList();
        var groups = metrics.GroupBy(m => m.Currency).ToList();
        ProjectPortfolioFinancialOverviewDto Summarize(List<ProjectFinancialMetrics> rows, string currency)
        {
            decimal? Sum(Func<ProjectFinancialMetrics, decimal?> get) => rows.Any(m => get(m) == null) ? null : rows.Sum(m => get(m)!.Value);
            var revenue = Sum(m => m.RecognizedRevenue); var cost = Sum(m => m.TotalCost);
            var profit = revenue - cost;
            return new()
            {
                Currency = currency, TotalContractValue = RoundMoney(Sum(m => m.ContractValue)),
                TotalRecognizedRevenue = RoundMoney(revenue), TotalCost = RoundMoney(cost), TotalBudgetCost = RoundMoney(Sum(m => m.BudgetCost)),
                GrossProfit = RoundMoney(profit), GrossMarginPercent = revenue > 0 && profit.HasValue ? Math.Round(profit.Value / revenue.Value * 100, 1) : null,
                MissingFinancialDataCount = rows.Count(m => m.RecognizedRevenue == null || m.TotalCost == null),
                IsComplete = rows.All(m => m.ContractValue.HasValue && m.RecognizedRevenue.HasValue && m.TotalCost.HasValue && m.BudgetCost.HasValue)
            };
        }
        if (groups.Count <= 1) return Summarize(metrics, groups.FirstOrDefault()?.Key ?? "VND");
        return new() { Currency = "MULTI", IsComplete = false,
            MissingFinancialDataCount = metrics.Count(m => m.RecognizedRevenue == null || m.TotalCost == null),
            ByCurrency = groups.OrderBy(g => g.Key).Select(g => Summarize(g.ToList(), g.Key)).ToList() };
    }

    private static List<ProjectFinancialTrendPointDto> BuildFinancialTrend(
        List<ProjectDashboardSourceItem> projects, List<(int Year, int Month)> months,
        Dictionary<ulong, ProjectDashboardFinanceSnapshot?> latest, DateOnly today)
    {
        var points = new List<ProjectFinancialTrendPointDto>();
        foreach (var (year, month) in months)
        {
            var end = new DateOnly(year, month, DateTime.DaysInMonth(year, month));
            decimal? revenue = 0m, cost = 0m;
            var rows = projects.Where(p => p.StartDate <= end).ToList();
            var mixed = rows.Select(p => p.ContractCurrency ?? "VND").Distinct(StringComparer.OrdinalIgnoreCase).Count() > 1;
            if (new DateOnly(year, month, 1) > today || mixed) { revenue = null; cost = null; }
            else
            {
                var cutoff = end < today ? end.ToDateTime(TimeOnly.MaxValue, DateTimeKind.Utc).AddHours(-7) : DateTime.UtcNow;
                foreach (var p in rows)
                {
                    var f = GetFinanceAsOf(p.Finances, cutoff);
                    revenue += f?.RecognizedRevenueCumulative;
                    cost += f?.ActualCostCumulative;
                }
            }
            points.Add(new() { Label = FormatMonthLabel(year, month, months), Year = year, Month = month,
                Revenue = RoundMoney(revenue), Cost = RoundMoney(cost), Profit = RoundMoney(revenue - cost) });
        }
        return points;
    }

    private static ProjectScheduleHealthDto BuildScheduleHealth(List<ProjectDashboardSourceItem> projects)
    {
        int onTrack = 0;
        int atRisk = 0;
        int delayed = 0;
        int notAssessed = 0;

        foreach (var project in projects)
        {
            var scheduleStatus = NormalizeScheduleStatus(project.ScheduleStatus);
            switch (scheduleStatus)
            {
                case nameof(ScheduleStatus.ON_TRACK):
                    onTrack++;
                    break;
                case nameof(ScheduleStatus.AT_RISK):
                    atRisk++;
                    break;
                case nameof(ScheduleStatus.DELAYED):
                    delayed++;
                    break;
                default:
                    notAssessed++;
                    break;
            }
        }

        int total = projects.Count;
        var onTrackPercent = RoundPercent(onTrack, total);
        var atRiskPercent = RoundPercent(atRisk, total);
        var delayedPercent = RoundPercent(delayed, total);
        var notAssessedPercent = RoundPercent(notAssessed, total);

        var items = new List<ProjectScheduleHealthItemDto>
        {
            new() { ScheduleStatus = nameof(ScheduleStatus.ON_TRACK), Count = onTrack, Percentage = onTrackPercent },
            new() { ScheduleStatus = nameof(ScheduleStatus.AT_RISK), Count = atRisk, Percentage = atRiskPercent },
            new() { ScheduleStatus = nameof(ScheduleStatus.DELAYED), Count = delayed, Percentage = delayedPercent }
        };

        if (notAssessed > 0)
        {
            items.Add(new ProjectScheduleHealthItemDto
            {
                ScheduleStatus = nameof(ScheduleStatus.NOT_ASSESSED),
                Count = notAssessed,
                Percentage = notAssessedPercent
            });
        }

        return new ProjectScheduleHealthDto
        {
            TotalProjects = total,
            OnTrackCount = onTrack,
            OnTrackPercent = onTrackPercent,
            AtRiskCount = atRisk,
            AtRiskPercent = atRiskPercent,
            DelayedCount = delayed,
            DelayedPercent = delayedPercent,
            NotAssessedCount = notAssessed,
            NotAssessedPercent = notAssessedPercent,
            Items = items
        };
    }

    private static ProjectDashboardFeaturedSectionDto BuildFeaturedProjects(
        List<ProjectDashboardSourceItem> projects,
        Dictionary<ulong, ProjectDashboardFinanceSnapshot?> latestFinanceByProject,
        GetProjectDashboardQuery request)
    {
        var activeTab = request.FeaturedTab switch
        {
            "IN_PROGRESS" => "IN_PROGRESS",
            "COMPLETED" or "ACCEPTED" => "COMPLETED",
            "DELAYED" => "DELAYED",
            _ => "ALL"
        };

        int inProgressCount = projects.Count(p => p.Status == nameof(ProjectStatus.IN_PROGRESS));
        int completedCount = projects.Count(p => p.Status == nameof(ProjectStatus.ACCEPTED));
        int delayedCount = projects.Count(p =>
            p.Status != nameof(ProjectStatus.CANCELLED) &&
            p.ScheduleStatus == nameof(ScheduleStatus.DELAYED));

        IEnumerable<ProjectDashboardSourceItem> filtered = activeTab switch
        {
            "IN_PROGRESS" => projects.Where(p => p.Status == nameof(ProjectStatus.IN_PROGRESS)),
            "COMPLETED" => projects.Where(p => p.Status == nameof(ProjectStatus.ACCEPTED)),
            "DELAYED" => projects.Where(p =>
                p.Status != nameof(ProjectStatus.CANCELLED) &&
                p.ScheduleStatus == nameof(ScheduleStatus.DELAYED)),
            _ => projects
        };

        var items = filtered
            .Select(project =>
            {
                latestFinanceByProject.TryGetValue(project.Id, out var latestFinance);
                var metrics = ComputeProjectFinancials(project, latestFinance);
                var profit = RoundMoney(metrics.RecognizedRevenue - metrics.TotalCost);
                decimal? profitMargin = metrics.RecognizedRevenue > 0m && profit.HasValue
                    ? Math.Round(profit.Value / metrics.RecognizedRevenue.Value * 100m, 1, MidpointRounding.AwayFromZero) : null;

                return new ProjectDashboardFeaturedItemDto
                {
                    Id = project.Id,
                    Code = project.Code,
                    Name = project.Name,
                    Status = string.IsNullOrWhiteSpace(project.Status) ? nameof(ProjectStatus.PLANNED) : project.Status,
                    ScheduleStatus = NormalizeScheduleStatus(project.ScheduleStatus),
                    CustomerPartnerId = project.CustomerPartnerId,
                    CustomerName = project.CustomerName,
                    ManagerUserId = project.ManagerUserId,
                    ManagerName = project.ManagerName,
                    PrimaryIndustryName = project.Industries.FirstOrDefault()?.Name,
                    Industries = project.Industries,
                    StartDate = project.StartDate,
                    PlannedEndDate = project.PlannedEndDate,
                    ActualEndDate = project.ActualEndDate,
                    ProgressPercent = project.ProgressPercent,
                    ContractValue = RoundMoney(metrics.ContractValue),
                    RecognizedRevenue = RoundMoney(metrics.RecognizedRevenue),
                    TotalCost = RoundMoney(metrics.TotalCost),
                    Profit = profit,
                    ProfitMarginPercent = profitMargin,
                    Currency = metrics.Currency
                };
            })
            .OrderByDescending(x => x.ContractValue)
            .ThenByDescending(x => x.RecognizedRevenue)
            .ThenByDescending(x => x.StartDate)
            .ThenByDescending(x => x.Id)
            .Take(request.FeaturedLimit)
            .ToList();

        return new ProjectDashboardFeaturedSectionDto
        {
            ActiveTab = activeTab,
            AllCount = projects.Count,
            InProgressCount = inProgressCount,
            CompletedCount = completedCount,
            DelayedCount = delayedCount,
            Items = items
        };
    }

    private static ProjectFinancialMetrics ComputeProjectFinancials(
        ProjectDashboardSourceItem project,
        ProjectDashboardFinanceSnapshot? finance)
    {
        var contractValue = project.ContractValue;
        var recognizedRevenue = finance?.RecognizedRevenueCumulative;
        var totalCost = finance?.ActualCostCumulative;
        var budgetCost = finance?.BudgetCost;
        var currency = !string.IsNullOrWhiteSpace(project.ContractCurrency)
            ? project.ContractCurrency
            : !string.IsNullOrWhiteSpace(finance?.Currency)
                ? finance.Currency
                : "VND";

        return new ProjectFinancialMetrics(contractValue, recognizedRevenue, totalCost, budgetCost, currency);
    }

    private static ProjectDashboardFinanceSnapshot? GetLatestFinance(
        List<ProjectDashboardFinanceSnapshot> finances) =>
        finances
            .OrderByDescending(f => f.RecordedAt)
            .ThenByDescending(f => f.Id)
            .FirstOrDefault();

    private static ProjectDashboardFinanceSnapshot? GetFinanceAsOf(
        List<ProjectDashboardFinanceSnapshot> finances,
        DateTime cutoffUtc) =>
        finances
            .Where(f => f.RecordedAt <= cutoffUtc)
            .OrderByDescending(f => f.RecordedAt)
            .ThenByDescending(f => f.Id)
            .FirstOrDefault();

    private static decimal CalculatePlannedProgress(ProjectDashboardSourceItem project, DateOnly asOfDate)
    {
        if (project.Status == nameof(ProjectStatus.ACCEPTED))
            return 100m;

        if (asOfDate < project.StartDate)
            return 0m;

        var plannedEnd = project.PlannedEndDate ?? project.PlannedAcceptanceDate;
        if (!plannedEnd.HasValue)
            return project.ProgressPercent;

        if (asOfDate >= plannedEnd.Value)
            return 100m;

        int totalDays = plannedEnd.Value.DayNumber - project.StartDate.DayNumber;
        if (totalDays <= 0)
            return 100m;

        int elapsedDays = asOfDate.DayNumber - project.StartDate.DayNumber;
        return Math.Clamp(Math.Round((decimal)elapsedDays / totalDays * 100m, 1, MidpointRounding.AwayFromZero), 0m, 100m);
    }

    private static decimal GetActualProgressAsOf(
        ProjectDashboardSourceItem project,
        DateOnly monthEnd,
        DateTime monthEndUtc,
        DateOnly today)
    {
        var snapshot = project.ProgressHistories
            .Where(h => h.RecordedAt <= monthEndUtc)
            .OrderByDescending(h => h.RecordedAt)
            .ThenByDescending(h => h.Id)
            .FirstOrDefault();

        if (snapshot != null)
            return snapshot.ProgressPercent;

        if (monthEnd >= today)
            return project.ProgressPercent;

        return 0m;
    }

    private static List<(int Year, int Month)> BuildTargetMonths(
        ResolvedPeriod period,
        List<ProjectDashboardSourceItem> projects,
        DateOnly today)
    {
        var months = new List<(int Year, int Month)>();

        if (period.PeriodType == nameof(DashboardPeriodType.Year) && period.ToDate.HasValue)
        {
            int year = period.ToDate.Value.Year;
            for (int m = 1; m <= 12; m++)
                months.Add((year, m));
            return months;
        }

        if (period.PeriodType == nameof(DashboardPeriodType.Quarter) && period.FromDate.HasValue && period.ToDate.HasValue)
        {
            int year = period.FromDate.Value.Year;
            for (int m = period.FromDate.Value.Month; m <= period.ToDate.Value.Month; m++)
                months.Add((year, m));
            return months;
        }

        if (period.PeriodType == nameof(DashboardPeriodType.Month) && period.ToDate.HasValue)
        {
            months.Add((period.ToDate.Value.Year, period.ToDate.Value.Month));
            return months;
        }

        if (period.FromDate.HasValue && period.ToDate.HasValue)
        {
            var cur = new DateOnly(period.FromDate.Value.Year, period.FromDate.Value.Month, 1);
            var end = new DateOnly(period.ToDate.Value.Year, period.ToDate.Value.Month, 1);
            while (cur <= end)
            {
                months.Add((cur.Year, cur.Month));
                cur = cur.AddMonths(1);
            }

            return months.Count > 24 ? months.TakeLast(24).ToList() : months;
        }

        // AllTime: show up to 12 most recent months ending at latest project/today.
        var maxDate = projects.Count > 0
            ? new[] { projects.Max(p => p.StartDate), today }.Max()
            : today;
        var minDate = projects.Count > 0
            ? projects.Min(p => p.StartDate)
            : new DateOnly(today.Year, 1, 1);

        var startMonth = new DateOnly(minDate.Year, minDate.Month, 1);
        var endMonth = new DateOnly(maxDate.Year, maxDate.Month, 1);
        while (startMonth <= endMonth)
        {
            months.Add((startMonth.Year, startMonth.Month));
            startMonth = startMonth.AddMonths(1);
        }

        return months.Count > 12 ? months.TakeLast(12).ToList() : months;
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

    private static string FormatMonthLabel(int year, int month, List<(int Year, int Month)> allMonths)
    {
        bool spansMultipleYears = allMonths.Select(m => m.Year).Distinct().Count() > 1;
        return spansMultipleYears ? $"T{month}/{year % 100:D2}" : $"T{month}";
    }

    private static string NormalizeScheduleStatus(string? scheduleStatus) =>
        string.IsNullOrWhiteSpace(scheduleStatus) ? nameof(ScheduleStatus.NOT_ASSESSED) : scheduleStatus;

    private static decimal RoundPercent(int count, int total) =>
        total > 0 ? Math.Round((decimal)count / total * 100m, 1, MidpointRounding.AwayFromZero) : 0m;

    private record ResolvedPeriod(string PeriodType, DateOnly? FromDate, DateOnly? ToDate, string DisplayText);

    private static decimal? RoundMoney(decimal? value) => value.HasValue ? Math.Round(value.Value, 2, MidpointRounding.AwayFromZero) : null;

    private record ProjectFinancialMetrics(
        decimal? ContractValue,
        decimal? RecognizedRevenue,
        decimal? TotalCost,
        decimal? BudgetCost,
        string Currency);
}
