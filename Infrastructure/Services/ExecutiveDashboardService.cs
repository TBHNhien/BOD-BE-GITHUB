using Application.Common.Localization;
using Application.Handlers.CompanyExpenses;
using Application.Handlers.Projects.Services;
using Application.Handlers.Dashboard.DTOs;
using Application.Handlers.Dashboard.Queries.GetExecutivePortfolio;
using Application.Handlers.Hr;
using Application.Handlers.Hr.DTOs;
using Application.Handlers.MonthlyMetrics;
using Application.Interfaces.Services;
using Domain.Entities.Business;
using Domain.Enums;
using Infrastructure.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;

namespace Infrastructure.Services;

public class ExecutiveDashboardService(
    MebiCoreDbContext context,
    ProjectSuggestedCostService suggestedCosts
) : IExecutiveDashboardService
{
    public async Task<ExecutiveOverviewResponse> GetOverviewAsync(
        ExecutiveDashboardFilterRequest filter,
        CancellationToken cancellationToken = default)
    {
        var period = ResolvePeriod(filter);
        var fromUtc = period.FromDate.ToDateTime(TimeOnly.MinValue, DateTimeKind.Utc);
        var toUtc = period.ToDate.ToDateTime(TimeOnly.MaxValue, DateTimeKind.Utc);
        var todaySea = DateOnly.FromDateTime(DateTime.UtcNow.AddHours(7));
        var segmentCutoff = period.ToDate > todaySea ? todaySea : period.ToDate;
        var compareCutoff = period.CompareToDate > todaySea ? todaySea : period.CompareToDate;
        var maxCutoff = segmentCutoff > compareCutoff ? segmentCutoff : compareCutoff;
        var suggestedContext = await suggestedCosts.LoadContextAsync(maxCutoff, cancellationToken);

        // Project scope includes activity overlap and dated financial reports, including cancelled projects.
        var currentProjects = await context.Projects
            .AsNoTracking().AsSplitQuery()
            .Include(p => p.CustomerPartner)
            .Include(p => p.Phases).ThenInclude(ph => ph.Finances)
            .Include(p => p.Contract).ThenInclude(c => c!.ValueReports)
            .Include(p => p.ARReports).Include(p => p.CostBreakdowns).Include(p => p.ProgressHistories)
            .Where(ProjectReportingScope.InPeriod(period.FromDate, period.ToDate))
            .Where(ProjectReportingScope.DashboardSegment())
            .Where(p => p.DeletedAt == null
                && (string.IsNullOrEmpty(filter.Currency) || p.Currency == filter.Currency))
            .ToListAsync(cancellationToken);

        var currentFinancialProjects = currentProjects
            .ToList();

        // Apply the same reporting scope and metric resolver to the comparison period.
        var compareProjects = await context.Projects
            .AsNoTracking().AsSplitQuery()
            .Include(p => p.Phases).ThenInclude(ph => ph.Finances)
            .Include(p => p.Contract).ThenInclude(c => c!.ValueReports)
            .Include(p => p.ARReports).Include(p => p.CostBreakdowns).Include(p => p.ProgressHistories)
            .Where(ProjectReportingScope.InPeriod(period.CompareFromDate, period.CompareToDate))
            .Where(ProjectReportingScope.DashboardSegment())
            .Where(p => p.DeletedAt == null
                        && (string.IsNullOrEmpty(filter.Currency) || p.Currency == filter.Currency))
            .ToListAsync(cancellationToken);

        var totalSaasProducts = await context.Products.CountAsync(cancellationToken);
        var minSubDate = period.CompareFromDate < period.FromDate ? period.CompareFromDate : period.FromDate;
        var minSubMonthStart = new DateOnly(minSubDate.Year, minSubDate.Month, 1);
        var maxSubDate = period.CompareToDate > period.ToDate ? period.CompareToDate : period.ToDate;
        var subscriptions = await context.SaasSubscriptions
            .AsNoTracking()
            .Where(s => s.DeletedAt == null
                        && (s.ProductId == null || (s.Product != null && s.Product.DeletedAt == null))
                        && (s.PartnerId == null || (s.Partner != null && s.Partner.DeletedAt == null && s.Partner.Status.ToUpper() != "DRAFT"))
                        && s.StartDate <= maxSubDate
                        && (s.EndDate == null || s.EndDate >= minSubMonthStart))
            .ToListAsync(cancellationToken);

        var currentSubscriptions = subscriptions.Where(x => x.Status.IsOperational() && x.StartDate <= period.ToDate && (x.EndDate == null || x.EndDate >= period.ToDate)).ToList();
        var previousSubscriptions = subscriptions.Where(x => x.Status.IsOperational() && x.StartDate <= period.CompareToDate && (x.EndDate == null || x.EndDate >= period.CompareToDate)).ToList();
        var revenueSaasProducts = currentSubscriptions
            .Where(x => x.Mrr > 0m && x.ProductId.HasValue)
            .Select(x => x.ProductId!.Value)
            .Distinct()
            .Count();
        var currentMrr = ProjectFinancials.SumComplete(currentSubscriptions.Select(x => x.Mrr));
        var previousMrr = ProjectFinancials.SumComplete(previousSubscriptions.Select(x => x.Mrr));
        var saasGrowthPercent = Percent(currentMrr - previousMrr, previousMrr);

        // 1. Period revenue across 5 segments (Project, SaaS, Digital Transformation, Training, Other) and financial performance
        var saasCurrencyMatches = string.IsNullOrWhiteSpace(filter.Currency)
            || string.Equals(filter.Currency.Trim(), "VND", StringComparison.OrdinalIgnoreCase);
        var saasSegmentRevenue = saasCurrencyMatches
            ? ComputeSaasSegmentRevenue(subscriptions, period.FromDate, segmentCutoff)
            : 0m;
        var compareSaasRevenue = saasCurrencyMatches
            ? ComputeSaasSegmentRevenue(subscriptions, period.CompareFromDate, compareCutoff)
            : 0m;

        var manualRevenueByMonth = new Dictionary<DateOnly, (decimal Training, decimal Other)>();
        if (saasCurrencyMatches)
        {
            var minManualMonth = new DateOnly(minSubDate.Year, minSubDate.Month, 1);
            var maxManualMonth = new DateOnly(maxSubDate.Year, maxSubDate.Month, 1);
            var manualFinanceRows = await context.MonthlyMetricSheets
                .AsNoTracking()
                .Where(s => s.Section == MonthlyMetricSection.FINANCE
                            && s.PeriodStart >= minManualMonth
                            && s.PeriodStart <= maxManualMonth)
                .SelectMany(s => s.Values
                    .Where(v => v.MetricCode == "revenueTraining" || v.MetricCode == "revenueOther")
                    .Select(v => new { s.PeriodStart, v.MetricCode, v.Value }))
                .ToListAsync(cancellationToken);

            foreach (var group in manualFinanceRows.GroupBy(x => x.PeriodStart))
            {
                var training = group.Where(x => x.MetricCode == "revenueTraining").Sum(x => x.Value);
                var other = group.Where(x => x.MetricCode == "revenueOther").Sum(x => x.Value);
                manualRevenueByMonth[group.Key] = (training, other);
            }
        }

        decimal trainingSegmentRevenue = 0m;
        decimal otherSegmentRevenue = 0m;
        if (saasCurrencyMatches && period.FromDate <= segmentCutoff)
        {
            var curFromMonth = new DateOnly(period.FromDate.Year, period.FromDate.Month, 1);
            var curToMonth = new DateOnly(segmentCutoff.Year, segmentCutoff.Month, 1);
            foreach (var (monthStart, entry) in manualRevenueByMonth)
            {
                if (monthStart >= curFromMonth && monthStart <= curToMonth)
                {
                    trainingSegmentRevenue += entry.Training;
                    otherSegmentRevenue += entry.Other;
                }
            }
        }

        decimal compareManualSegmentRevenue = 0m;
        if (saasCurrencyMatches && period.CompareFromDate <= compareCutoff)
        {
            var cmpFromMonth = new DateOnly(period.CompareFromDate.Year, period.CompareFromDate.Month, 1);
            var cmpToMonth = new DateOnly(compareCutoff.Year, compareCutoff.Month, 1);
            foreach (var (monthStart, entry) in manualRevenueByMonth)
            {
                if (monthStart >= cmpFromMonth && monthStart <= cmpToMonth)
                {
                    compareManualSegmentRevenue += entry.Training + entry.Other;
                }
            }
        }

        var projectCurrencies = currentFinancialProjects
            .Select(p => p.Currency)
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .ToList();
        var effectiveCurrencies = new HashSet<string>(projectCurrencies, StringComparer.OrdinalIgnoreCase);
        if (saasSegmentRevenue > 0m || trainingSegmentRevenue > 0m || otherSegmentRevenue > 0m)
            effectiveCurrencies.Add("VND");
        var isMultiCurrency = effectiveCurrencies.Count > 1;
        var resolvedCurrency = isMultiCurrency
            ? "MULTI"
            : effectiveCurrencies.FirstOrDefault() ?? (string.IsNullOrWhiteSpace(filter.Currency) ? "VND" : filter.Currency.Trim().ToUpperInvariant());

        decimal projectSegmentRevenue = 0m;
        decimal dxSegmentRevenue = 0m;
        var hasProjectRevenue = false;
        decimal? cost = null;

        if (!isMultiCurrency)
        {
            foreach (var p in currentFinancialProjects)
            {
                if (period.FromDate <= segmentCutoff)
                {
                    var periodRev = ProjectFinancials.ProjectForPeriod(p, period.FromDate, segmentCutoff).RecognizedRevenueCumulative;
                    if (periodRev.HasValue)
                    {
                        hasProjectRevenue = true;
                        if (ProjectReportingScope.IsDigitalTransformation(p))
                            dxSegmentRevenue += periodRev.Value;
                        else if (ProjectReportingScope.IsRegularProject(p))
                            projectSegmentRevenue += periodRev.Value;
                    }
                }

                var pCost = GetFinanceAsOf(p, period.ToDate, suggestedContext)?.ActualCostCumulative;
                if (pCost.HasValue) cost = (cost ?? 0m) + pCost.Value;
            }
        }
        else
        {
            saasSegmentRevenue = 0m;
            trainingSegmentRevenue = 0m;
            otherSegmentRevenue = 0m;
        }

        var totalSegmentRevenue = isMultiCurrency
            ? 0m
            : projectSegmentRevenue + saasSegmentRevenue + dxSegmentRevenue + trainingSegmentRevenue + otherSegmentRevenue;
        decimal? revenue = isMultiCurrency
            ? null
            : (hasProjectRevenue || saasSegmentRevenue > 0m || trainingSegmentRevenue > 0m || otherSegmentRevenue > 0m
                ? totalSegmentRevenue
                : null);
        decimal? pnl = revenue - cost;

        var compareCurrencies = new HashSet<string>(
            compareProjects.Select(p => GetFinanceAsOf(p, period.CompareToDate, suggestedContext)?.Currency ?? p.Currency),
            StringComparer.OrdinalIgnoreCase);
        if (compareSaasRevenue > 0m || compareManualSegmentRevenue > 0m)
            compareCurrencies.Add("VND");
        var isCompareMultiCurrency = compareCurrencies.Count > 1;

        decimal compareProjectRevenue = 0m;
        var hasCompareProjectRevenue = false;
        decimal? compareCost = null;

        if (!isCompareMultiCurrency)
        {
            foreach (var p in compareProjects)
            {
                if (period.CompareFromDate <= compareCutoff)
                {
                    var pRev = ProjectFinancials.ProjectForPeriod(p, period.CompareFromDate, compareCutoff).RecognizedRevenueCumulative;
                    if (pRev.HasValue)
                    {
                        hasCompareProjectRevenue = true;
                        compareProjectRevenue += pRev.Value;
                    }
                }

                var pCost = GetFinanceAsOf(p, period.CompareToDate, suggestedContext)?.ActualCostCumulative;
                if (pCost.HasValue) compareCost = (compareCost ?? 0m) + pCost.Value;
            }
        }

        decimal? compareRevenue = isCompareMultiCurrency
            ? null
            : (hasCompareProjectRevenue || compareSaasRevenue > 0m || compareManualSegmentRevenue > 0m
                ? compareProjectRevenue + compareSaasRevenue + compareManualSegmentRevenue
                : null);
        decimal? comparePnl = compareRevenue - compareCost;

        var missingCount = currentFinancialProjects.Count(p => GetFinanceAsOf(p, period.ToDate, suggestedContext) is not { RecognizedRevenueCumulative: not null, ActualCostCumulative: not null });
        var revenueGrowth = Percent(revenue - compareRevenue, compareRevenue);
        var pnlGrowth = Percent(pnl - comparePnl, comparePnl);
        var costRatio = Percent(cost, revenue);
        var netMargin = Percent(pnl, revenue);
        const decimal annualTargetMargin = 32.0m;
        var exceedTargetPoints = netMargin - annualTargetMargin;
        var grossProfit = revenue - cost;
        decimal? operatingCost = null;
        var netProfit = pnl;

        // 2. Revenue breakdown across 5 segments (Project and DX use the same accepted-phase contract value basis as FinancialPerformance)
        var segmentItems = new List<ExecutiveRevenueSegmentItemDto>
        {
            new() { Key = "PROJECT", Revenue = projectSegmentRevenue },
            new() { Key = "SAAS", Revenue = saasSegmentRevenue },
            new() { Key = "DIGITAL_TRANSFORMATION", Revenue = dxSegmentRevenue },
            new() { Key = "TRAINING", Revenue = trainingSegmentRevenue },
            new() { Key = "OTHER", Revenue = otherSegmentRevenue }
        };
        var breakdownTotal = segmentItems.Sum(item => item.Revenue);
        NormalizeSegmentPercentages(segmentItems, breakdownTotal);

        var revenueBySegment = new ExecutiveRevenueBySegmentDto
        {
            TotalRevenue = breakdownTotal,
            Currency = resolvedCurrency,
            Items = segmentItems
        };

        var financialEfficiency = await BuildFinancialEfficiencyAsync(
            period,
            revenueBySegment.TotalRevenue,
            resolvedCurrency,
            isMultiCurrency,
            cancellationToken);

        // 3. Financial trend data points use the same revenue basis as FinancialPerformance.
        var monthlyTrend = GenerateTrendPoints(
            period,
            currentFinancialProjects,
            subscriptions,
            manualRevenueByMonth,
            saasCurrencyMatches);

        // Project metadata is current; financial values follow the reporting cutoff.
        var totalActiveProjects = currentProjects
            .Count(p => p.Status == nameof(ProjectStatus.IN_PROGRESS));

        var onScheduleProjects = currentProjects
            .Count(p => p.Status == nameof(ProjectStatus.IN_PROGRESS)
                        && p.ScheduleStatus == nameof(ScheduleStatus.ON_TRACK));

        var projectsAdded = currentProjects.Count;

        var officialPartnersQuery = context.Partners
            .AsNoTracking()
            .Where(p => p.Status.ToUpper() != "DRAFT");
        var totalPartners = await officialPartnersQuery.CountAsync(cancellationToken);
        var newPartnersInPeriod = await officialPartnersQuery
            .CountAsync(p => p.CreatedAt >= fromUtc && p.CreatedAt <= toUtc, cancellationToken);

        var headcountStatuses = HrEmployeeStatusExtensions.HeadcountStatuses;
        var resignedStatuses = HrEmployeeStatusExtensions.ResignedStatuses;

        var totalActiveEmployees = await context.HrEmployees
            .AsNoTracking()
            .CountAsync(e => !e.IsDeletedAtSource && headcountStatuses.Contains(e.Status), cancellationToken);

        var newHiresInPeriod = await context.HrEmployees
            .AsNoTracking()
            .CountAsync(e => !e.IsDeletedAtSource
                             && e.JoinDate >= period.FromDate
                             && e.JoinDate <= period.ToDate, cancellationToken);

        var resignationsInPeriod = await context.HrEmployees
            .AsNoTracking()
            .CountAsync(e => !e.IsDeletedAtSource
                             && resignedStatuses.Contains(e.Status)
                             && e.ResignDate != null
                             && e.ResignDate >= period.FromDate
                             && e.ResignDate <= period.ToDate, cancellationToken);

        var lastHrSyncedAt = await context.HrSyncLogs
            .AsNoTracking()
            .Where(l => l.Status == HrSyncStatus.SUCCESS)
            .OrderByDescending(l => l.CompletedAt)
            .Select(l => l.CompletedAt)
            .FirstOrDefaultAsync(cancellationToken);

        var openStages = CrmPipelineStageExtensions.OpenStagesWithLegacy;
        var openOpportunityValue = await context.CrmOpportunities
            .AsNoTracking()
            .Where(o => openStages.Contains(o.Stage))
            .SumAsync(o => o.ExpectedValue, cancellationToken);

        return new ExecutiveOverviewResponse
        {
            PeriodInfo = new DashboardPeriodInfoDto
            {
                PeriodType = period.PeriodType,
                FromDate = period.FromDate,
                ToDate = period.ToDate,
                CompareFromDate = period.CompareFromDate,
                CompareToDate = period.CompareToDate,
                DisplayText = period.DisplayText
            },
            FinancialPerformance = new FinancialPerformanceDto
            {
                IsComplete = missingCount == 0 && !isMultiCurrency,
                MissingFinancialDataCount = missingCount,
                Revenue = revenue,
                RevenueGrowthPercent = revenueGrowth,
                Cost = cost,
                CostRatioPercent = costRatio,
                PnL = pnl,
                PnlGrowthPercent = pnlGrowth,
                Currency = resolvedCurrency
            },
            ProfitMargin = new ProfitMarginDto
            {
                NetMarginPercent = netMargin,
                AnnualTargetMarginPercent = annualTargetMargin,
                ExceedTargetPoints = exceedTargetPoints,
                GrossProfit = grossProfit,
                OperatingCost = operatingCost,
                NetProfit = netProfit,
                Currency = resolvedCurrency
            },
            RevenueBySegment = revenueBySegment,
            FinancialEfficiency = financialEfficiency,
            MonthlyTrend = monthlyTrend,
            ProjectsKpi = new ProjectKpiDto
            {
                ActiveCount = totalActiveProjects,
                OnScheduleCount = onScheduleProjects,
                AddedComparedToLastPeriod = projectsAdded
            },
            SaasProductsKpi = new SaasProductKpiDto
            {
                TotalCount = totalSaasProducts,
                RevenueGeneratingCount = revenueSaasProducts,
                GrowthPercent = saasGrowthPercent
            },
            PartnersKpi = new PartnerKpiDto
            {
                TotalCount = totalPartners,
                NewInPeriodCount = newPartnersInPeriod,
                AddedComparedToLastPeriod = newPartnersInPeriod
            },
            HrKpi = new HrKpiDto
            {
                TotalActiveEmployees = totalActiveEmployees,
                NewHiresInPeriod = newHiresInPeriod,
                ResignationsInPeriod = resignationsInPeriod,
                LastSyncedAt = lastHrSyncedAt
            },
            OpenOpportunityValue = openOpportunityValue
        };
    }

    public async Task<ExecutiveHrOverviewResponse> GetHrOverviewAsync(
        ExecutiveDashboardFilterRequest filter,
        CancellationToken cancellationToken = default)
    {
        var period = ResolvePeriod(filter);

        var departments = await context.HrDepartments
            .AsNoTracking()
            .Where(d => d.IsActive)
            .OrderBy(d => d.Name)
            .ToListAsync(cancellationToken);

        var employees = await context.HrEmployees
            .AsNoTracking()
            .Where(e => !e.IsDeletedAtSource)
            .ToListAsync(cancellationToken);

        var lastSyncedAt = await context.HrSyncLogs
            .AsNoTracking()
            .Where(l => l.Status == HrSyncStatus.SUCCESS)
            .OrderByDescending(l => l.CompletedAt)
            .Select(l => l.CompletedAt)
            .FirstOrDefaultAsync(cancellationToken);

        var headcountEmployees = employees.Where(e => e.Status.CountsTowardHeadcount()).ToList();

        var summary = new HrSummaryDto
        {
            TotalEmployees = headcountEmployees.Count,
            NewHiresInPeriod = employees.Count(e => e.JoinDate >= period.FromDate && e.JoinDate <= period.ToDate),
            ResignationsInPeriod = employees.Count(e =>
                e.Status.IsResignedOrInactive()
                && e.ResignDate.HasValue
                && e.ResignDate.Value >= period.FromDate
                && e.ResignDate.Value <= period.ToDate),
            ActiveCount = employees.Count(e => e.Status == HrEmployeeStatus.ACTIVE),
            OnboardingCount = employees.Count(e => e.Status == HrEmployeeStatus.ONBOARDING),
            OffboardingCount = employees.Count(e => e.Status == HrEmployeeStatus.OFFBOARDING),
            OnLeaveCount = employees.Count(e => e.Status == HrEmployeeStatus.ON_LEAVE),
            TerminatedCount = employees.Count(e => e.Status == HrEmployeeStatus.TERMINATED),
            InactiveCount = employees.Count(e => e.Status == HrEmployeeStatus.INACTIVE),
            LastSyncedAt = lastSyncedAt
        };

        var employeesByDeptId = employees
            .Where(e => e.DepartmentId.HasValue)
            .GroupBy(e => e.DepartmentId!.Value)
            .ToDictionary(g => g.Key, g => g.ToList());

        var departmentBreakdowns = departments
            .Select(d =>
            {
                employeesByDeptId.TryGetValue(d.Id, out var deptEmployees);
                deptEmployees ??= [];

                return new HrDepartmentHeadcountDto
                {
                    DepartmentId = d.Id,
                    ExternalId = d.ExternalId,
                    Code = d.Code,
                    Name = d.Name,
                    EmployeeCount = deptEmployees.Count(e => e.Status.CountsTowardHeadcount()),
                    NewHiresInPeriod = deptEmployees.Count(e => e.JoinDate >= period.FromDate && e.JoinDate <= period.ToDate),
                    ResignationsInPeriod = deptEmployees.Count(e =>
                        e.Status.IsResignedOrInactive()
                        && e.ResignDate.HasValue
                        && e.ResignDate.Value >= period.FromDate
                        && e.ResignDate.Value <= period.ToDate)
                };
            })
            .OrderByDescending(d => d.EmployeeCount)
            .ThenBy(d => d.Name)
            .ToList();

        var activeDeptIds = departments.Select(d => d.Id).ToHashSet();
        var unassignedEmployees = employees
            .Where(e => !e.DepartmentId.HasValue || !activeDeptIds.Contains(e.DepartmentId.Value))
            .ToList();

        if (unassignedEmployees.Any(e => e.Status.CountsTowardHeadcount()))
        {
            departmentBreakdowns.Add(new HrDepartmentHeadcountDto
            {
                DepartmentId = null,
                ExternalId = null,
                Code = "UNASSIGNED",
                Name = L.Get("Common_UnassignedDepartment"),
                EmployeeCount = unassignedEmployees.Count(e => e.Status.CountsTowardHeadcount()),
                NewHiresInPeriod = unassignedEmployees.Count(e => e.JoinDate >= period.FromDate && e.JoinDate <= period.ToDate),
                ResignationsInPeriod = unassignedEmployees.Count(e =>
                    e.Status.IsResignedOrInactive()
                    && e.ResignDate.HasValue
                    && e.ResignDate.Value >= period.FromDate
                    && e.ResignDate.Value <= period.ToDate)
            });
        }

        var orgChart = BuildOrgChart(headcountEmployees);

        var comparison = new HrComparisonDto
        {
            HeadcountAtPeriodEnd = CountEmployedOn(employees, period.ToDate),
            HeadcountAtComparePeriodEnd = CountEmployedOn(employees, period.CompareToDate),
            NewHiresInComparePeriod = CountHires(employees, period.CompareFromDate, period.CompareToDate),
            ResignationsInComparePeriod = CountResignations(employees, period.CompareFromDate, period.CompareToDate)
        };
        var monthly = BuildHrMonthly(employees, period.FromDate, period.ToDate);
        var workforce = HrWorkforceCalculator.FromEntries(
                await LoadHeadcountEntriesAsync(period.ToDate, cancellationToken),
                period.FromDate, period.ToDate, period.CompareFromDate, period.CompareToDate)
            ?? HrWorkforceCalculator.Build(
                false,
                new(comparison.HeadcountAtPeriodEnd, summary.NewHiresInPeriod, summary.ResignationsInPeriod,
                    comparison.HeadcountAtPeriodEnd, 0m),
                new(comparison.HeadcountAtComparePeriodEnd, comparison.NewHiresInComparePeriod,
                    comparison.ResignationsInComparePeriod, comparison.HeadcountAtComparePeriodEnd, 0m),
                monthly);

        return new ExecutiveHrOverviewResponse
        {
            PeriodInfo = new DashboardPeriodInfoDto
            {
                PeriodType = period.PeriodType,
                FromDate = period.FromDate,
                ToDate = period.ToDate,
                CompareFromDate = period.CompareFromDate,
                CompareToDate = period.CompareToDate,
                DisplayText = period.DisplayText
            },
            Summary = summary,
            Departments = departmentBreakdowns,
            OrgChart = orgChart,
            Comparison = comparison,
            Monthly = monthly,
            Tenures = BuildHrTenures(employees, period.ToDate),
            Workforce = workforce
        };
    }

    // Từ đầu năm trước: đủ cho kỳ so sánh và cho quân số của tháng gần nhất có nhập.
    private async Task<Dictionary<DateOnly, Dictionary<string, decimal>>> LoadHeadcountEntriesAsync(
        DateOnly to, CancellationToken cancellationToken)
    {
        string[] codes =
        [
            MonthlyHeadcount.Code, MonthlyHeadcount.ExistingCode, MonthlyHeadcount.OfficialCode,
            MonthlyHeadcount.HiresCode, MonthlyHeadcount.LeaversCode,
            .. MonthlyHeadcount.LegacyEmployeeLevelCodes
        ];
        var from = new DateOnly(to.Year - 1, 1, 1);
        var rows = await context.MonthlyMetricSheets
            .AsNoTracking()
            .Where(s => s.Section == MonthlyMetricSection.HR_METRICS && s.PeriodStart >= from && s.PeriodStart <= to)
            .SelectMany(s => s.Values
                .Where(v => codes.Contains(v.MetricCode))
                .Select(v => new { s.PeriodStart, v.MetricCode, v.Value }))
            .ToListAsync(cancellationToken);

        return rows
            .GroupBy(x => x.PeriodStart)
            .ToDictionary(g => g.Key, g => g.ToDictionary(x => x.MetricCode, x => x.Value));
    }

    // Quân số theo ngày: vào làm trước hoặc đúng ngày đó và chưa nghỉ (nghỉ việc mà thiếu ngày nghỉ thì không tính).
    private static bool WasEmployedOn(HrEmployee e, DateOnly day) =>
        e.JoinDate <= day
        && (e.ResignDate.HasValue ? e.ResignDate.Value > day : !e.Status.IsResignedOrInactive());

    private static int CountEmployedOn(List<HrEmployee> employees, DateOnly day) =>
        employees.Count(e => WasEmployedOn(e, day));

    private static int CountHires(List<HrEmployee> employees, DateOnly from, DateOnly to) =>
        employees.Count(e => e.JoinDate >= from && e.JoinDate <= to);

    private static int CountResignations(List<HrEmployee> employees, DateOnly from, DateOnly to) =>
        employees.Count(e => e.Status.IsResignedOrInactive()
                             && e.ResignDate.HasValue
                             && e.ResignDate.Value >= from
                             && e.ResignDate.Value <= to);

    private static List<HrMonthlyPointDto> BuildHrMonthly(List<HrEmployee> employees, DateOnly from, DateOnly to)
    {
        var points = new List<HrMonthlyPointDto>();
        var cursor = new DateOnly(from.Year, from.Month, 1);
        // Tối đa 24 tháng để khoảng tùy chọn rất dài không làm nặng truy vấn.
        while (cursor <= to && points.Count < 24)
        {
            var monthEnd = new DateOnly(cursor.Year, cursor.Month, DateTime.DaysInMonth(cursor.Year, cursor.Month));
            var opening = CountEmployedOn(employees, cursor.AddDays(-1));
            var closing = CountEmployedOn(employees, monthEnd);
            var resignations = CountResignations(employees, cursor, monthEnd);
            var average = (opening + closing) / 2m;
            points.Add(new HrMonthlyPointDto
            {
                Month = cursor,
                Headcount = closing,
                EmployeeCount = closing,
                NonEmployeeCount = 0,
                NewHires = CountHires(employees, cursor, monthEnd),
                Resignations = resignations,
                AttritionPercent = average > 0 ? Math.Round(resignations / average * 100m, 1) : 0m
            });
            cursor = cursor.AddMonths(1);
        }
        return points;
    }

    private static List<HrTenureBucketDto> BuildHrTenures(List<HrEmployee> employees, DateOnly asOf)
    {
        var present = employees.Where(e => WasEmployedOn(e, asOf)).ToList();
        int Days(HrEmployee e) => asOf.DayNumber - e.JoinDate.DayNumber;
        return
        [
            new HrTenureBucketDto { Code = "Under3Months", EmployeeCount = present.Count(e => Days(e) < 90) },
            new HrTenureBucketDto { Code = "From3To6Months", EmployeeCount = present.Count(e => Days(e) >= 90 && Days(e) < 180) },
            new HrTenureBucketDto { Code = "From6To12Months", EmployeeCount = present.Count(e => Days(e) >= 180 && Days(e) < 365) },
            new HrTenureBucketDto { Code = "Over1Year", EmployeeCount = present.Count(e => Days(e) >= 365) }
        ];
    }

    private static List<HrOrgChartNodeDto> BuildOrgChart(List<HrEmployee> activeEmployees)
    {
        if (activeEmployees.Count == 0)
            return [];

        var byExternalId = activeEmployees
            .GroupBy(e => e.ExternalId, StringComparer.OrdinalIgnoreCase)
            .ToDictionary(g => g.Key, g => g.First(), StringComparer.OrdinalIgnoreCase);

        var childrenByManager = new Dictionary<string, List<HrEmployee>>(StringComparer.OrdinalIgnoreCase);
        var roots = new List<HrEmployee>();

        foreach (var emp in activeEmployees.OrderBy(e => e.EmployeeCode).ThenBy(e => e.FullName))
        {
            var managerExtId = emp.ManagerExternalEmployeeId;
            var hasActiveManager = !string.IsNullOrWhiteSpace(managerExtId)
                                   && !string.Equals(managerExtId, emp.ExternalId, StringComparison.OrdinalIgnoreCase)
                                   && byExternalId.ContainsKey(managerExtId);

            if (hasActiveManager)
            {
                if (!childrenByManager.TryGetValue(managerExtId!, out var list))
                {
                    list = [];
                    childrenByManager[managerExtId!] = list;
                }
                list.Add(emp);
            }
            else
            {
                roots.Add(emp);
            }
        }

        var visited = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        var result = new List<HrOrgChartNodeDto>();

        foreach (var root in roots)
        {
            if (visited.Contains(root.ExternalId))
                continue;
            result.Add(BuildOrgNode(root, childrenByManager, visited));
        }

        // Guard against disconnected cycles where every node in a cycle points to another active node.
        foreach (var emp in activeEmployees.OrderBy(e => e.EmployeeCode))
        {
            if (!visited.Contains(emp.ExternalId))
                result.Add(BuildOrgNode(emp, childrenByManager, visited));
        }

        return result
            .OrderByDescending(n => n.TotalSubordinateCount)
            .ThenBy(n => n.EmployeeCode)
            .ToList();
    }

    private static HrOrgChartNodeDto BuildOrgNode(
        HrEmployee employee,
        Dictionary<string, List<HrEmployee>> childrenByManager,
        HashSet<string> visited)
    {
        visited.Add(employee.ExternalId);

        var node = new HrOrgChartNodeDto
        {
            Id = employee.Id,
            ExternalId = employee.ExternalId,
            EmployeeCode = employee.EmployeeCode,
            FullName = employee.FullName,
            JobTitle = employee.JobTitle,
            DepartmentCode = employee.DepartmentCode,
            DepartmentName = employee.DepartmentName,
            Status = employee.Status.ToString()
        };

        if (childrenByManager.TryGetValue(employee.ExternalId, out var directReports))
        {
            foreach (var child in directReports)
            {
                if (visited.Contains(child.ExternalId))
                    continue;
                node.Children.Add(BuildOrgNode(child, childrenByManager, visited));
            }
        }

        node.DirectReportCount = node.Children.Count;
        node.TotalSubordinateCount = node.Children.Sum(c => 1 + c.TotalSubordinateCount);
        return node;
    }

    public async Task<ExecutivePortfolioResponse> GetPortfolioAsync(
        GetExecutivePortfolioQuery filter,
        CancellationToken cancellationToken = default)
    {
        var period = ResolvePeriod(filter);

        // Load the complete reporting scope before taking featured rows.
        var allPeriodProjects = await context.Projects
            .AsNoTracking()
            .AsSplitQuery()
            .Include(p => p.CustomerPartner)
            .Include(p => p.ProjectIndustries)
                .ThenInclude(pi => pi.Industry)
            .Include(p => p.Phases).ThenInclude(ph => ph.Finances)
            .Include(p => p.Contract).ThenInclude(c => c!.ValueReports)
            .Include(p => p.ARReports).Include(p => p.CostBreakdowns).Include(p => p.ProgressHistories)
            .Where(ProjectReportingScope.InPeriod(period.FromDate, period.ToDate))
            .Where(ProjectReportingScope.DashboardSegment(filter.IsDigitalTransformation))
            .Where(p => p.DeletedAt == null
                && (string.IsNullOrEmpty(filter.Currency) || p.Currency == filter.Currency))
            .OrderByDescending(p => p.StartDate)
            .ToListAsync(cancellationToken);

        decimal? pipelineRevenue = 0;
        int atRiskCount = 0;
        int delayedCount = 0;
        int onTrackCount = 0;
        int notAssessedCount = 0;

        var portfolioToday = DateOnly.FromDateTime(DateTime.UtcNow.AddHours(7));
        var portfolioCutoff = period.ToDate > portfolioToday ? portfolioToday : period.ToDate;
        var projectRevenues = allPeriodProjects.ToDictionary(
            p => p.Id,
            p => period.FromDate <= portfolioCutoff
                ? ProjectFinancials.ProjectForPeriod(p, period.FromDate, portfolioCutoff).RecognizedRevenueCumulative
                : null);

        foreach (var p in allPeriodProjects)
        {
            pipelineRevenue += projectRevenues[p.Id] ?? 0m;


            var scheduleStatus = string.IsNullOrWhiteSpace(p.ScheduleStatus)
                ? nameof(ScheduleStatus.NOT_ASSESSED)
                : p.ScheduleStatus;

            switch (scheduleStatus)
            {
                case nameof(ScheduleStatus.AT_RISK):
                    atRiskCount++;
                    break;
                case nameof(ScheduleStatus.DELAYED):
                    delayedCount++;
                    break;
                case nameof(ScheduleStatus.ON_TRACK):
                    onTrackCount++;
                    break;
                default:
                    notAssessedCount++;
                    break;
            }
        }

        var byCurrency = allPeriodProjects.GroupBy(p => p.Currency).Select(g => new ProjectPortfolioCurrencyDto
        {
            Currency = g.Key,
            ProjectCount = g.Count(),
            ContractValue = g.Sum(p => projectRevenues[p.Id] ?? 0m),
        }).OrderBy(x => x.Currency).ToList();
        if (byCurrency.Count > 1) pipelineRevenue = null;
        int highRiskCount = atRiskCount + delayedCount;
        int totalProjectCount = allPeriodProjects.Count;

        var projectItems = allPeriodProjects
            .Select(p =>
            {
                var industryNames = p.ProjectIndustries
                    .Where(pi => pi.Industry != null && pi.Industry.DeletedAt == null)
                    .Select(pi => pi.Industry!.Name)
                    .Where(n => !string.IsNullOrWhiteSpace(n))
                    .ToList();
                var industryName = industryNames.Count > 0 ? string.Join(", ", industryNames) : string.Empty;

                return new ProjectPortfolioItemDto
                {
                    Id = p.Id,
                    Code = p.Code,
                    Name = p.Name,
                    IndustryName = industryName,
                    ContractRevenue = projectRevenues[p.Id] ?? 0m,
                    Currency = p.Currency,
                    ProgressPercent = p.ProgressHistories.Where(h => h.ReportDate <= portfolioCutoff).OrderByDescending(h => h.ReportDate).ThenByDescending(h => h.RecordedAt).ThenByDescending(h => h.Id).FirstOrDefault()?.ProgressPercent,
                    ScheduleStatus = string.IsNullOrWhiteSpace(p.ScheduleStatus) ? nameof(ScheduleStatus.NOT_ASSESSED) : p.ScheduleStatus,
                    Status = string.IsNullOrWhiteSpace(p.Status) ? nameof(ProjectStatus.PLANNED) : p.Status,
                    StartDate = p.StartDate,
                    IsDigitalTransformation = ProjectReportingScope.IsDigitalTransformation(p)
                };
            })
            .OrderByDescending(x => x.ContractRevenue.HasValue)
            .ThenByDescending(x => x.ContractRevenue)
            .ThenByDescending(x => x.StartDate)
            .ThenBy(x => x.Id)
            .Take(30)
            .ToList();

        // SaaS values come from recurring subscriptions, never ProjectProduct associations.
        var products = await context.Products.AsNoTracking().ToListAsync(cancellationToken);
        var subscriptions = await context.SaasSubscriptions.AsNoTracking().ToListAsync(cancellationToken);
        var currentActiveSubs = subscriptions.Where(x => x.Status.IsOperational() && x.StartDate <= period.ToDate && (x.EndDate == null || x.EndDate >= period.ToDate)).ToList();
        var previousActiveSubs = subscriptions.Where(x => x.Status.IsOperational() && x.StartDate <= period.CompareToDate && (x.EndDate == null || x.EndDate >= period.CompareToDate)).ToList();

        var saasItems = products.Select(product =>
        {
            var currentEntries = currentActiveSubs.Where(x => x.ProductId == product.Id).ToList();
            var previousEntries = previousActiveSubs.Where(x => x.ProductId == product.Id).ToList();
            var arr = ProjectFinancials.SumComplete(currentEntries.Select(x => x.Mrr)) * 12;
            var oldArr = ProjectFinancials.SumComplete(previousEntries.Select(x => x.Mrr)) * 12;
            return new SaasProductItemDto
            {
                Id = product.Id,
                Code = product.Code,
                Name = product.Name,
                Arr = arr,
                GrowthPercent = Percent(arr - oldArr, oldArr),
                CustomerCount = currentEntries
                    .Select(GetSaasCustomerKey)
                    .Where(k => k != null)
                    .Distinct()
                    .Count()
            };
        }).OrderByDescending(x => x.Arr).ThenBy(x => x.Id).Take(20).ToList();

        // 3. Retrieve featured ecosystem partners (excluding DRAFT; counting distinct non-deleted linked projects)
        var partners = await context.Partners
            .AsNoTracking()
            .Where(p => p.Status.ToUpper() != "DRAFT")
            .Include(p => p.ProjectPartners)
                .ThenInclude(pp => pp.Project)
            .OrderByDescending(p => p.ProjectPartners
                .Where(pp => pp.Project.DeletedAt == null)
                .Select(pp => pp.ProjectId)
                .Distinct()
                .Count())
            .Take(10)
            .ToListAsync(cancellationToken);

        var partnerItems = partners.Select(p => new FeaturedPartnerDto
        {
            Id = p.Id,
            Code = p.Code,
            Name = p.Name,
            PartnerType = p.PartnerType ?? string.Empty,
            LinkedProjectCount = p.ProjectPartners
                .Where(pp => pp.Project != null && pp.Project.DeletedAt == null)
                .Select(pp => pp.ProjectId)
                .Distinct()
                .Count()
        }).ToList();

        // 4. Ecosystem coverage ratio (excluding soft-deleted partners, projects, and industries)
        var totalIndustries = await context.Industries.CountAsync(cancellationToken);
        var coveredIndustries = totalIndustries > 0
            ? await context.ProjectPartners
                .Where(pp => pp.Project.DeletedAt == null
                             && pp.Partner.DeletedAt == null
                             && pp.Partner.Status.ToUpper() != "DRAFT")
                .SelectMany(pp => pp.Project.ProjectIndustries.Where(pi => pi.Industry.DeletedAt == null).Select(pi => pi.IndustryId))
                .Distinct()
                .CountAsync(cancellationToken)
            : 0;

        decimal coveragePercent = totalIndustries > 0
            ? Math.Round(((decimal)coveredIndustries / totalIndustries) * 100, 1)
            : 0m;

        string ratioText = totalIndustries > 0 ? $"{coveredIndustries}/{totalIndustries}" : "0/0";

        return new ExecutivePortfolioResponse
        {
            PeriodInfo = new DashboardPeriodInfoDto
            {
                PeriodType = period.PeriodType,
                FromDate = period.FromDate,
                ToDate = period.ToDate,
                CompareFromDate = period.CompareFromDate,
                CompareToDate = period.CompareToDate,
                DisplayText = period.DisplayText
            },
            Summary = new ProjectPortfolioSummaryDto
            {
                TotalPipelineRevenue = pipelineRevenue,
                AtRiskCount = atRiskCount,
                DelayedCount = delayedCount,
                OnTrackCount = onTrackCount,
                NotAssessedCount = notAssessedCount,
                HighRiskCount = highRiskCount,
                TotalProjectCount = totalProjectCount,
                Currency = byCurrency.Count > 1 ? "MULTI" : byCurrency.FirstOrDefault()?.Currency ?? "VND",
                ByCurrency = byCurrency
            },
            Projects = projectItems,
            SaasProducts = saasItems,
            FeaturedPartners = partnerItems,
            EcosystemCoverage = new EcosystemCoverageDto
            {
                CoveredIndustries = coveredIndustries,
                TotalIndustries = totalIndustries,
                RatioText = ratioText,
                CoveragePercent = coveragePercent
            }
        };
    }

    private static List<FinancialTrendPointDto> GenerateTrendPoints(
        ResolvedPeriod period,
        List<Project> periodFinancialProjects,
        List<SaasSubscription> subscriptions,
        Dictionary<DateOnly, (decimal Training, decimal Other)> manualRevenueByMonth,
        bool saasCurrencyMatches)
    {
        var points = new List<FinancialTrendPointDto>();
        List<(int Year, int Month)> targetMonths = [];

        if (period.PeriodType == nameof(DashboardPeriodType.Year))
        {
            // Return all 12 months (T1 -> T12) of the selected year
            int year = period.ToDate.Year;
            for (int m = 1; m <= 12; m++)
            {
                targetMonths.Add((year, m));
            }
        }
        else if (period.PeriodType == nameof(DashboardPeriodType.Quarter))
        {
            // Return the exact months of the selected quarter (Q1: 1..3; Q2: 4..6; Q3: 7..9; Q4: 10..12)
            int qYear = period.FromDate.Year;
            for (int m = period.FromDate.Month; m <= period.ToDate.Month; m++)
            {
                targetMonths.Add((qYear, m));
            }
        }
        else if (period.PeriodType == nameof(DashboardPeriodType.Month))
        {
            // Return a single column for the selected month
            targetMonths.Add((period.ToDate.Year, period.ToDate.Month));
        }
        else
        {
            // Custom or Day: return all months spanning from FromDate to ToDate
            var cur = new DateOnly(period.FromDate.Year, period.FromDate.Month, 1);
            var endMonth = new DateOnly(period.ToDate.Year, period.ToDate.Month, 1);
            while (cur <= endMonth)
            {
                targetMonths.Add((cur.Year, cur.Month));
                cur = cur.AddMonths(1);
            }
        }

        if (targetMonths.Count == 0)
        {
            return points;
        }

        bool spansMultipleYears = targetMonths.Select(x => x.Year).Distinct().Count() > 1;
        var todaySea = DateOnly.FromDateTime(DateTime.UtcNow.AddHours(7));

        foreach (var (year, month) in targetMonths)
        {
            var firstOfMonth = new DateOnly(year, month, 1);
            if (firstOfMonth > todaySea)
            {
                points.Add(new FinancialTrendPointDto
                {
                    Label = spansMultipleYears ? $"T{month}/{year % 100:D2}" : $"T{month}",
                    Revenue = null,
                    Cost = null,
                    PnL = null
                });
                continue;
            }

            var monthStart = period.FromDate > firstOfMonth ? period.FromDate : firstOfMonth;
            var monthEnd = new DateOnly(year, month, DateTime.DaysInMonth(year, month));
            if (period.ToDate < monthEnd) monthEnd = period.ToDate;
            var monthCutoff = monthEnd > todaySea ? todaySea : monthEnd;

            var monthProjects = periodFinancialProjects
                .Where(p => ProjectReportingScope.Contains(p, new DateOnly(year, 1, 1), new DateOnly(year, month, DateTime.DaysInMonth(year, month))))
                .ToList();

            decimal? mRev = null;
            decimal? mCost = null;

            foreach (var p in monthProjects)
            {
                if (monthStart > monthCutoff) continue;
                var latestFinance = ProjectFinancials.ProjectForPeriod(p, monthStart, monthCutoff);
                if (latestFinance != null)
                {
                    // Dự án chưa nhập tài chính được bỏ qua, không làm trống cả tháng.
                    var (pRev, pCost, _) = CalculateProjectFinancials(latestFinance);
                    if (pRev.HasValue)
                    {
                        mRev = (mRev ?? 0m) + pRev.Value;
                    }
                    if (pCost.HasValue) mCost = (mCost ?? 0) + pCost;
                }
            }

            var monthSaasRev = saasCurrencyMatches && monthStart <= monthCutoff
                ? ComputeSaasSegmentRevenue(subscriptions, monthStart, monthCutoff)
                : 0m;
            if (monthSaasRev > 0m)
                mRev = (mRev ?? 0m) + monthSaasRev;

            var monthManualRev = saasCurrencyMatches && monthStart <= monthCutoff
                && manualRevenueByMonth.TryGetValue(firstOfMonth, out var manualMonth)
                ? manualMonth.Training + manualMonth.Other
                : 0m;
            if (monthManualRev > 0m)
                mRev = (mRev ?? 0m) + monthManualRev;

            var monthCurrencies = new HashSet<string>(
                monthProjects.Select(p => p.Currency),
                StringComparer.OrdinalIgnoreCase);
            if (monthSaasRev > 0m || monthManualRev > 0m)
                monthCurrencies.Add("VND");

            decimal? mPnl = mRev - mCost;
            if (monthCurrencies.Count > 1)
                mRev = mCost = mPnl = null;

            points.Add(new FinancialTrendPointDto
            {
                Label = spansMultipleYears ? $"T{month}/{year % 100:D2}" : $"T{month}",
                Revenue = mRev,
                Cost = mCost,
                PnL = mPnl
            });
        }

        return points;
    }

    private static void NormalizeSegmentPercentages(List<ExecutiveRevenueSegmentItemDto> items, decimal totalRevenue)
    {
        if (totalRevenue <= 0m)
        {
            foreach (var item in items)
                item.Percentage = 0m;
            return;
        }

        foreach (var item in items)
            item.Percentage = Math.Round(item.Revenue / totalRevenue * 100m, 1, MidpointRounding.AwayFromZero);

        var diff = 100.0m - items.Sum(x => x.Percentage);
        if (diff == 0m)
            return;

        var largest = items
            .Where(x => x.Revenue > 0m)
            .OrderByDescending(x => x.Revenue)
            .FirstOrDefault();

        if (largest != null)
            largest.Percentage = Math.Max(0m, largest.Percentage + diff);
    }

    private static (decimal? Revenue, decimal? Cost, decimal? PnL) CalculateProjectFinancials(ProjectFinance finance)
    {
        var revenue = finance.RecognizedRevenueCumulative;
        var cost = finance.ActualCostCumulative;
        return (revenue, cost, revenue - cost);
    }

    private static decimal? Percent(decimal? numerator, decimal? denominator) =>
        numerator.HasValue && denominator > 0 ? Math.Round(numerator.Value / denominator.Value * 100, 1) : null;

    private static string? GetSaasCustomerKey(SaasSubscription subscription) =>
        subscription.PartnerId.HasValue
            ? $"P:{subscription.PartnerId.Value}"
            : string.IsNullOrWhiteSpace(subscription.CustomerName)
                ? null
                : $"N:{subscription.CustomerName.Trim().ToLowerInvariant()}";

    private static ProjectFinance GetFinanceAsOf(Project p, DateOnly date, ProjectSuggestedCostContext? suggestedCostContext = null)
    {
        var today = DateOnly.FromDateTime(DateTime.UtcNow.AddHours(7));
        var effectiveDate = date > today ? today : date;
        return ProjectFinancials.Project(p, effectiveDate, suggestedCostContext?.ResolveForProject(p, effectiveDate));
    }

    private async Task<ExecutiveFinancialEfficiencyDto> BuildFinancialEfficiencyAsync(
        ResolvedPeriod period,
        decimal periodRevenue,
        string currency,
        bool isMultiCurrency,
        CancellationToken cancellationToken)
    {
        var fromMonth = new DateOnly(period.FromDate.Year, period.FromDate.Month, 1);
        var toMonth = new DateOnly(period.ToDate.Year, period.ToDate.Month, 1);
        var lastFullYear = period.ToDate.Year - (period.ToDate is { Month: 12, Day: 31 } ? 0 : 1);

        var allCategories = await context.CompanyExpenseCategories
            .IgnoreQueryFilters()
            .AsNoTracking()
            .ToListAsync(cancellationToken);
        var commissionCategoryIds = allCategories
            .Where(CompanyCommission.IsCategory)
            .Select(c => c.Id)
            .ToHashSet();

        var expenseTotal = await context.CompanyExpenses
            .AsNoTracking()
            .Where(x => x.DeletedAt == null
                        && x.Amount.HasValue
                        && !commissionCategoryIds.Contains(x.CategoryId)
                        && x.PeriodStart >= period.FromDate
                        && x.PeriodStart <= period.ToDate
                        && (x.PeriodType != ExpensePeriodType.YEAR || x.PeriodStart.Year <= lastFullYear))
            .SumAsync(x => x.Amount ?? 0m, cancellationToken);

        var projectCommissions = await context.Projects
            .AsNoTracking()
            .Where(x => x.DeletedAt == null && x.CommissionAmount > 0m && x.Currency == "VND")
            .Select(x => new { StartDate = x.ActualStartDate ?? x.StartDate, x.CommissionAmount })
            .ToListAsync(cancellationToken);
        var subscriptionCommissions = await context.SaasSubscriptions
            .AsNoTracking()
            .Where(x => x.DeletedAt == null && x.CommissionAmount > 0m)
            .Select(x => new { StartDate = (DateOnly?)x.StartDate, x.CommissionAmount })
            .ToListAsync(cancellationToken);

        var commissionTotal = projectCommissions.Concat(subscriptionCommissions)
            .Where(x => x.StartDate.HasValue)
            .Select(x => new
            {
                Month = new DateOnly(x.StartDate!.Value.Year, x.StartDate.Value.Month, 1),
                Amount = x.CommissionAmount ?? 0m
            })
            .Where(x => x.Month >= fromMonth && x.Month <= toMonth)
            .Sum(x => x.Amount);

        var manualFinancePeriodRows = await context.MonthlyMetricSheets
            .AsNoTracking()
            .Where(s => s.Section == MonthlyMetricSection.FINANCE
                        && s.PeriodStart >= fromMonth
                        && s.PeriodStart <= toMonth)
            .SelectMany(s => s.Values
                .Where(v => v.MetricCode == "opportunityTotal" || v.MetricCode == MonthlyTaxAmount.TaxableProfitCode)
                .Select(v => new { v.MetricCode, v.Value }))
            .ToListAsync(cancellationToken);

        var opportunityRows = manualFinancePeriodRows.Where(v => v.MetricCode == "opportunityTotal").Select(v => v.Value).ToList();
        decimal? opportunityTotal = opportunityRows.Count > 0 ? opportunityRows.Sum() : null;
        var periodTaxableProfit = manualFinancePeriodRows
            .Where(v => v.MetricCode == MonthlyTaxAmount.TaxableProfitCode)
            .Sum(v => v.Value);

        var totalRevenue = isMultiCurrency ? 0m : periodRevenue;
        var totalCost = isMultiCurrency ? 0m : expenseTotal + commissionTotal;
        var profitBeforeTax = totalRevenue - totalCost;
        var isProfit = profitBeforeTax >= 0m;
        var taxAmount = isMultiCurrency ? 0m : MonthlyTaxAmount.Compute(periodTaxableProfit);
        var netProfit = profitBeforeTax - taxAmount;

        decimal revenuePercent;
        decimal costPercent;
        decimal taxPercent;
        decimal? netProfitPercent;

        if (isProfit)
        {
            revenuePercent = totalRevenue > 0m ? 100m : 0m;
            costPercent = totalRevenue > 0m ? Math.Round(totalCost / totalRevenue * 100m, 1, MidpointRounding.AwayFromZero) : 0m;
            taxPercent = totalRevenue > 0m ? Math.Round(taxAmount / totalRevenue * 100m, 1, MidpointRounding.AwayFromZero) : 0m;
            netProfitPercent = totalRevenue > 0m ? Math.Round(netProfit / totalRevenue * 100m, 1, MidpointRounding.AwayFromZero) : 0m;
        }
        else
        {
            var scaleTotal = totalRevenue + totalCost;
            revenuePercent = scaleTotal > 0m ? Math.Round(totalRevenue / scaleTotal * 100m, 1, MidpointRounding.AwayFromZero) : 0m;
            costPercent = scaleTotal > 0m ? Math.Round(totalCost / scaleTotal * 100m, 1, MidpointRounding.AwayFromZero) : 0m;
            taxPercent = scaleTotal > 0m ? Math.Round(taxAmount / scaleTotal * 100m, 1, MidpointRounding.AwayFromZero) : 0m;
            netProfitPercent = null;
        }

        return new ExecutiveFinancialEfficiencyDto
        {
            Revenue = totalRevenue,
            Cost = totalCost,
            ProfitBeforeTax = profitBeforeTax,
            TaxRatePercent = 20.0m,
            TaxAmount = taxAmount,
            NetProfit = netProfit,
            IsProfit = isProfit,
            RevenuePercent = revenuePercent,
            CostPercent = costPercent,
            TaxPercent = taxPercent,
            NetProfitPercent = netProfitPercent,
            OpportunityTotal = opportunityTotal,
            Currency = currency
        };
    }

    private static decimal ComputeSaasSegmentRevenue(
        List<SaasSubscription> subscriptions, DateOnly fromDate, DateOnly cutoff)
    {
        if (fromDate > cutoff) return 0m;
        decimal total = 0m;
        var cursor = new DateOnly(fromDate.Year, fromDate.Month, 1);
        var lastMonth = new DateOnly(cutoff.Year, cutoff.Month, 1);
        while (cursor <= lastMonth)
        {
            var monthStart = cursor;
            var monthEnd = new DateOnly(cursor.Year, cursor.Month, DateTime.DaysInMonth(cursor.Year, cursor.Month));
            var effectiveEnd = monthEnd > cutoff ? cutoff : monthEnd;

            foreach (var s in subscriptions)
            {
                if (!s.Mrr.HasValue) continue;
                var revenueGenerating =
                    s.StartDate <= effectiveEnd &&
                    (!s.EndDate.HasValue || s.EndDate.Value >= monthStart) &&
                    (s.Status.IsOperational() || (s.EndDate.HasValue && s.EndDate.Value >= monthStart));
                if (revenueGenerating)
                    total += s.Mrr.Value;
            }

            cursor = cursor.AddMonths(1);
        }
        return total;
    }

    public async Task<ExecutiveCustomerSegmentsResponse> GetCustomerSegmentsAsync(
        ExecutiveDashboardFilterRequest filter,
        CancellationToken cancellationToken = default)
    {
        var hasPeriodFilter = filter.PeriodType.HasValue
                              || filter.FromDate.HasValue
                              || filter.ToDate.HasValue
                              || filter.Year.HasValue
                              || filter.Quarter.HasValue
                              || filter.Month.HasValue
                              || filter.SpecificDay.HasValue;

        ResolvedPeriod? period = hasPeriodFilter ? ResolvePeriod(filter) : null;

        // 1. Project segment: distinct non-digital-transformation customer/partner IDs across non-cancelled projects
        var projectsQuery = context.Projects
            .AsNoTracking()
            .Where(p => p.DeletedAt == null && p.Status != nameof(ProjectStatus.CANCELLED));

        if (period != null)
            // Ngày bắt đầu hiệu lực = StartDate, thiếu thì lấy ngày ký hợp đồng chính; không có cả hai thì không tính.
            projectsQuery = projectsQuery.Where(p => (p.StartDate ?? p.Contract!.SignedDate) <= period.ToDate);

        var projectInfo = await projectsQuery
            .Select(p => new
            {
                p.Id,
                p.CustomerPartnerId,
                IsDraftCustomer = p.CustomerPartner != null && p.CustomerPartner.DeletedAt == null && p.CustomerPartner.Status.ToUpper() == "DRAFT",
                IsDigitalTransformation = p.CustomerPartner != null && p.CustomerPartner.DeletedAt == null && p.CustomerPartner.Status.ToUpper() != "DRAFT" && p.CustomerPartner.IsDigitalTransformation,
                ProvinceId = p.CustomerPartner != null && p.CustomerPartner.DeletedAt == null && p.CustomerPartner.Status.ToUpper() != "DRAFT" ? p.CustomerPartner.ProvinceId : null
            })
            .ToListAsync(cancellationToken);

        var regularProjectInfo = projectInfo.Where(p => !p.IsDigitalTransformation).ToList();
        var regularProjectIds = regularProjectInfo.Select(p => p.Id).ToList();
        var projectCustomerIds = regularProjectInfo
            .Where(p => p.CustomerPartnerId.HasValue && !p.IsDraftCustomer)
            .Select(p => p.CustomerPartnerId!.Value)
            .ToHashSet();

        if (regularProjectIds.Count > 0)
        {
            var linkedPartnerIds = await context.ProjectPartners
                .AsNoTracking()
                .Where(pp => regularProjectIds.Contains(pp.ProjectId)
                             && pp.Partner.DeletedAt == null
                             && pp.Partner.Status.ToUpper() != "DRAFT"
                             && !pp.Partner.IsDigitalTransformation)
                .Select(pp => pp.PartnerId)
                .Distinct()
                .ToListAsync(cancellationToken);

            foreach (var partnerId in linkedPartnerIds)
                projectCustomerIds.Add(partnerId);
        }

        var projectCount = projectCustomerIds.Count;

        // 2. SaaS segment: distinct active customers from saas_subscriptions (prefer partnerId, fallback customerName; exclude DRAFT partners)
        var operationalSaasStatuses = SaasSubscriptionStatusExtensions.OperationalStatuses;
        var saasQuery = context.SaasSubscriptions
            .AsNoTracking()
            .Where(s => s.DeletedAt == null
                        && (s.ProductId == null || (s.Product != null && s.Product.DeletedAt == null))
                        && operationalSaasStatuses.Contains(s.Status)
                        && (s.PartnerId == null || (s.Partner != null && s.Partner.DeletedAt == null && s.Partner.Status.ToUpper() != "DRAFT")));

        if (period != null)
        {
            saasQuery = saasQuery.Where(s =>
                s.StartDate <= period.ToDate &&
                (s.EndDate == null || s.EndDate >= period.FromDate));
        }

        var saasCustomers = await saasQuery
            .Select(s => new { s.PartnerId, s.CustomerName })
            .ToListAsync(cancellationToken);

        var saasCount = saasCustomers
            .Select(s => s.PartnerId.HasValue
                ? $"P:{s.PartnerId.Value}"
                : string.IsNullOrWhiteSpace(s.CustomerName)
                    ? null
                    : $"N:{s.CustomerName.Trim().ToLowerInvariant()}")
            .Where(key => key != null)
            .Distinct()
            .Count();

        // 3. Digital Transformation segment: distinct provinces across non-cancelled DT projects
        var digitalTransformationCount = projectInfo
            .Where(p => p.IsDigitalTransformation && p.ProvinceId.HasValue)
            .Select(p => p.ProvinceId!.Value)
            .Distinct()
            .Count();

        var totalCount = projectCount + saasCount + digitalTransformationCount;

        // 4. Monthly trend (T1..T12 of target year) for 3-line customer distribution chart
        var trendYear = period?.ToDate.Year ?? filter.Year ?? DateTime.UtcNow.Year;
        var trendYearStart = new DateOnly(trendYear, 1, 1);
        var trendYearEnd = new DateOnly(trendYear, 12, 31);

        var trendProjects = await context.Projects
            .AsNoTracking()
            .Where(p => p.DeletedAt == null
                        && p.Status != nameof(ProjectStatus.CANCELLED)
                        && (p.StartDate ?? p.Contract!.SignedDate) <= trendYearEnd)
            .Select(p => new
            {
                p.Id,
                StartDate = p.StartDate ?? p.Contract!.SignedDate,
                p.CustomerPartnerId,
                IsDraftCustomer = p.CustomerPartner != null && p.CustomerPartner.DeletedAt == null && p.CustomerPartner.Status.ToUpper() == "DRAFT",
                IsDigitalTransformation = p.CustomerPartner != null && p.CustomerPartner.DeletedAt == null && p.CustomerPartner.Status.ToUpper() != "DRAFT" && p.CustomerPartner.IsDigitalTransformation,
                ProvinceId = p.CustomerPartner != null && p.CustomerPartner.DeletedAt == null && p.CustomerPartner.Status.ToUpper() != "DRAFT" ? p.CustomerPartner.ProvinceId : null
            })
            .ToListAsync(cancellationToken);

        var trendRegularProjectIds = trendProjects
            .Where(p => !p.IsDigitalTransformation)
            .Select(p => p.Id)
            .ToList();

        var trendLinkedPartnersByProject = new Dictionary<ulong, List<ulong>>();
        if (trendRegularProjectIds.Count > 0)
        {
            var trendLinked = await context.ProjectPartners
                .AsNoTracking()
                .Where(pp => trendRegularProjectIds.Contains(pp.ProjectId)
                             && pp.Partner.DeletedAt == null
                             && pp.Partner.Status.ToUpper() != "DRAFT"
                             && !pp.Partner.IsDigitalTransformation)
                .Select(pp => new { pp.ProjectId, pp.PartnerId })
                .ToListAsync(cancellationToken);

            foreach (var link in trendLinked)
            {
                if (!trendLinkedPartnersByProject.TryGetValue(link.ProjectId, out var list))
                {
                    list = [];
                    trendLinkedPartnersByProject[link.ProjectId] = list;
                }
                list.Add(link.PartnerId);
            }
        }

        var trendSaas = await context.SaasSubscriptions
            .AsNoTracking()
            .Where(s => s.DeletedAt == null
                        && (s.ProductId == null || (s.Product != null && s.Product.DeletedAt == null))
                        && operationalSaasStatuses.Contains(s.Status)
                        && (s.PartnerId == null || (s.Partner != null && s.Partner.DeletedAt == null && s.Partner.Status.ToUpper() != "DRAFT"))
                        && s.StartDate <= trendYearEnd
                        && (s.EndDate == null || s.EndDate >= trendYearStart))
            .Select(s => new { s.StartDate, s.EndDate, s.PartnerId, s.CustomerName })
            .ToListAsync(cancellationToken);

        var monthlyTrend = new List<ExecutiveCustomerSegmentMonthlyPointDto>(12);
        for (var month = 1; month <= 12; month++)
        {
            var monthStart = new DateOnly(trendYear, month, 1);
            var monthEnd = new DateOnly(trendYear, month, DateTime.DaysInMonth(trendYear, month));

            var monthProjectCustomerIds = new HashSet<ulong>();
            var monthDxProvinceIds = new HashSet<ulong>();

            foreach (var p in trendProjects)
            {
                if (!p.StartDate.HasValue || p.StartDate.Value > monthEnd)
                    continue;

                if (p.IsDigitalTransformation)
                {
                    if (p.ProvinceId.HasValue)
                        monthDxProvinceIds.Add(p.ProvinceId.Value);
                }
                else
                {
                    if (p.CustomerPartnerId.HasValue && !p.IsDraftCustomer)
                        monthProjectCustomerIds.Add(p.CustomerPartnerId.Value);

                    if (trendLinkedPartnersByProject.TryGetValue(p.Id, out var linkedIds))
                    {
                        foreach (var partnerId in linkedIds)
                            monthProjectCustomerIds.Add(partnerId);
                    }
                }
            }

            var monthSaasCount = trendSaas
                .Where(s => s.StartDate <= monthEnd && (s.EndDate == null || s.EndDate >= monthStart))
                .Select(s => s.PartnerId.HasValue
                    ? $"P:{s.PartnerId.Value}"
                    : string.IsNullOrWhiteSpace(s.CustomerName)
                        ? null
                        : $"N:{s.CustomerName.Trim().ToLowerInvariant()}")
                .Where(key => key != null)
                .Distinct()
                .Count();

            monthlyTrend.Add(new ExecutiveCustomerSegmentMonthlyPointDto
            {
                Month = month,
                Label = $"T{month}",
                ProjectCount = monthProjectCustomerIds.Count,
                SaasCount = monthSaasCount,
                DigitalTransformationCount = monthDxProvinceIds.Count
            });
        }

        static decimal CalcPercent(int count, int total) =>
            total > 0 ? Math.Round((decimal)count / total * 100m, 1) : 0m;

        return new ExecutiveCustomerSegmentsResponse
        {
            PeriodInfo = period == null
                ? null
                : new DashboardPeriodInfoDto
                {
                    PeriodType = period.PeriodType,
                    FromDate = period.FromDate,
                    ToDate = period.ToDate,
                    CompareFromDate = period.CompareFromDate,
                    CompareToDate = period.CompareToDate,
                    DisplayText = period.DisplayText
                },
            TotalCount = totalCount,
            MonthlyTrend = monthlyTrend,
            Segments =
            [
                new ExecutiveCustomerSegmentItemDto
                {
                    Segment = "PROJECT",
                    Label = L.Get("Aop_RevenueSource_Project"),
                    Count = projectCount,
                    Percentage = CalcPercent(projectCount, totalCount),
                    Unit = "CUSTOMER"
                },
                new ExecutiveCustomerSegmentItemDto
                {
                    Segment = "SAAS",
                    Label = "SaaS",
                    Count = saasCount,
                    Percentage = CalcPercent(saasCount, totalCount),
                    Unit = "CUSTOMER"
                },
                new ExecutiveCustomerSegmentItemDto
                {
                    Segment = "DIGITAL_TRANSFORMATION",
                    Label = L.Get("Aop_RevenueSource_DigitalTransformation"),
                    Count = digitalTransformationCount,
                    Percentage = CalcPercent(digitalTransformationCount, totalCount),
                    Unit = "PROVINCE"
                }
            ]
        };
    }

    private static ResolvedPeriod ResolvePeriod(ExecutiveDashboardFilterRequest filter)
    {
        DateOnly fromDate;
        DateOnly toDate;
        DateOnly compareFromDate;
        DateOnly compareToDate;
        string displayText;

        // Use Vietnam timezone (UTC+7) to avoid date shift between 00:00 and 06:59 local time
        var now = DateTime.UtcNow.AddHours(7);
        var today = DateOnly.FromDateTime(now);

        // If PeriodType is omitted: auto-detect from parameters or default to today
        var effectivePeriodType = filter.PeriodType ?? (
            filter.FromDate.HasValue && filter.ToDate.HasValue ? DashboardPeriodType.Custom :
            filter.Month.HasValue ? DashboardPeriodType.Month :
            filter.Quarter.HasValue ? DashboardPeriodType.Quarter :
            filter.Year.HasValue ? DashboardPeriodType.Year :
            DashboardPeriodType.Day // Default to today when omitted
        );

        string periodTypeStr = effectivePeriodType.ToString();

        switch (effectivePeriodType)
        {
            case DashboardPeriodType.Day:
                {
                    var day = filter.SpecificDay ?? filter.FromDate ?? today;
                    fromDate = day;
                    toDate = day;
                    compareFromDate = day.AddDays(-1);
                    compareToDate = day.AddDays(-1);
                    displayText = day.ToString("dd/MM/yyyy");
                    break;
                }

            case DashboardPeriodType.Quarter:
                {
                    int year = Math.Clamp(filter.Year ?? (filter.ToDate?.Year ?? now.Year), 2000, 2100);
                    int quarter = Math.Clamp(filter.Quarter ?? (filter.ToDate.HasValue
                        ? (filter.ToDate.Value.Month - 1) / 3 + 1
                        : (now.Month - 1) / 3 + 1), 1, 4);

                    int startMonth = (quarter - 1) * 3 + 1;
                    int endMonth = startMonth + 2;

                    fromDate = new DateOnly(year, startMonth, 1);
                    toDate = new DateOnly(year, endMonth, DateTime.DaysInMonth(year, endMonth));
                    if (filter.CompareMode == DashboardCompareMode.PreviousPeriod)
                    {
                        compareFromDate = fromDate.AddMonths(-3);
                        compareToDate = fromDate.AddDays(-1);
                    }
                    else
                    {
                        compareFromDate = fromDate.AddYears(-1);
                        compareToDate = toDate.AddYears(-1);
                    }
                    displayText = L.Get("Common_Period_Quarter", quarter, year);
                    break;
                }

            case DashboardPeriodType.Year:
                {
                    int year = Math.Clamp(filter.Year ?? (filter.ToDate?.Year ?? now.Year), 2000, 2100);
                    fromDate = new DateOnly(year, 1, 1);
                    toDate = new DateOnly(year, 12, 31);
                    compareFromDate = fromDate.AddYears(-1);
                    compareToDate = toDate.AddYears(-1);
                    displayText = L.Get("Common_Period_Year", year);
                    break;
                }

            case DashboardPeriodType.Custom:
                {
                    toDate = filter.ToDate ?? today;
                    fromDate = filter.FromDate ?? toDate.AddDays(-30);

                    if (fromDate > toDate)
                    {
                        (fromDate, toDate) = (toDate, fromDate);
                    }

                    int daysSpan = toDate.DayNumber - fromDate.DayNumber + 1;
                    compareFromDate = fromDate.AddDays(-daysSpan);
                    compareToDate = toDate.AddDays(-daysSpan);
                    displayText = $"{fromDate:dd/MM/yyyy} - {toDate:dd/MM/yyyy}";
                    break;
                }

            case DashboardPeriodType.Month:
            default:
                {
                    int year = Math.Clamp(filter.Year ?? (filter.ToDate?.Year ?? now.Year), 2000, 2100);
                    int month = Math.Clamp(filter.Month ?? (filter.ToDate?.Month ?? now.Month), 1, 12);

                    fromDate = new DateOnly(year, month, 1);
                    toDate = new DateOnly(year, month, DateTime.DaysInMonth(year, month));

                    if (filter.CompareMode == DashboardCompareMode.PreviousPeriod)
                    {
                        compareFromDate = fromDate.AddMonths(-1);
                        compareToDate = fromDate.AddDays(-1);
                    }
                    else
                    {
                        compareFromDate = new DateOnly(year - 1, month, 1);
                        compareToDate = new DateOnly(year - 1, month, DateTime.DaysInMonth(year - 1, month));
                    }
                    displayText = L.Get("Common_Period_Month", month, year);
                    break;
                }
        }

        return new ResolvedPeriod(fromDate, toDate, compareFromDate, compareToDate, displayText, periodTypeStr);
    }

    private record ResolvedPeriod(
        DateOnly FromDate,
        DateOnly ToDate,
        DateOnly CompareFromDate,
        DateOnly CompareToDate,
        string DisplayText,
        string PeriodType
    );
}
