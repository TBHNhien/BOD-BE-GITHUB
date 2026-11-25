using Application.Handlers.Dashboard.DTOs;
using Application.Interfaces.Services;
using Domain.Entities.Business;
using Domain.Enums;
using Infrastructure.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace Infrastructure.Services;

public class ExecutiveDashboardService(
    MebiCoreDbContext context
) : IExecutiveDashboardService
{
    public async Task<ExecutiveOverviewResponse> GetOverviewAsync(
        ExecutiveDashboardFilterRequest filter,
        CancellationToken cancellationToken = default)
    {
        var period = ResolvePeriod(filter);
        var fromUtc = period.FromDate.ToDateTime(TimeOnly.MinValue, DateTimeKind.Utc);
        var toUtc = period.ToDate.ToDateTime(TimeOnly.MaxValue, DateTimeKind.Utc);
        var compareFromUtc = period.CompareFromDate.ToDateTime(TimeOnly.MinValue, DateTimeKind.Utc);
        var compareToUtc = period.CompareToDate.ToDateTime(TimeOnly.MaxValue, DateTimeKind.Utc);

        // 1. Retrieve current period financial data
        var currentFinances = await context.ProjectFinances
            .AsNoTracking()
            .Where(f => f.RecordedAt >= fromUtc && f.RecordedAt <= toUtc && f.Project.DeletedAt == null)
            .ToListAsync(cancellationToken);

        decimal revenue = 0;
        decimal cost = 0;
        decimal pnl = 0;

        if (currentFinances.Count > 0)
        {
            var latestFinances = currentFinances
                .GroupBy(f => f.ProjectId)
                .Select(g => g.OrderByDescending(f => f.RecordedAt).First())
                .ToList();

            revenue = latestFinances.Sum(f => f.ContractRevenue);
            cost = latestFinances.Sum(f => f.ActualCostCumulative > 0 ? f.ActualCostCumulative : f.BudgetCost);
            pnl = latestFinances.Sum(f => (f.ForecastPnL.HasValue && f.ForecastPnL.Value != 0)
                ? f.ForecastPnL.Value
                : (f.ContractRevenue - (f.ActualCostCumulative > 0 ? f.ActualCostCumulative : f.BudgetCost)));
        }
        else
        {
            // Fallback: Retrieve latest finances of active projects in the period
            var activeProjectFinances = await context.Projects
                .AsNoTracking()
                .Where(p => p.StartDate <= period.ToDate && (p.ActualEndDate == null || p.ActualEndDate >= period.FromDate) && p.DeletedAt == null)
                .SelectMany(p => p.Finances.OrderByDescending(f => f.RecordedAt).Take(1))
                .ToListAsync(cancellationToken);

            if (activeProjectFinances.Count > 0)
            {
                revenue = activeProjectFinances.Sum(f => f.ContractRevenue);
                cost = activeProjectFinances.Sum(f => f.ActualCostCumulative > 0 ? f.ActualCostCumulative : f.BudgetCost);
                pnl = activeProjectFinances.Sum(f => (f.ForecastPnL.HasValue && f.ForecastPnL.Value != 0)
                    ? f.ForecastPnL.Value
                    : (f.ContractRevenue - (f.ActualCostCumulative > 0 ? f.ActualCostCumulative : f.BudgetCost)));
            }
        }

        // 2. Retrieve comparison period financial data
        var compareFinances = await context.ProjectFinances
            .AsNoTracking()
            .Where(f => f.RecordedAt >= compareFromUtc && f.RecordedAt <= compareToUtc && f.Project.DeletedAt == null)
            .ToListAsync(cancellationToken);

        decimal compareRevenue = 0;
        decimal comparePnl = 0;

        if (compareFinances.Count > 0)
        {
            var latestCompareFinances = compareFinances
                .GroupBy(f => f.ProjectId)
                .Select(g => g.OrderByDescending(f => f.RecordedAt).First())
                .ToList();

            compareRevenue = latestCompareFinances.Sum(f => f.ContractRevenue);
            comparePnl = latestCompareFinances.Sum(f => (f.ForecastPnL.HasValue && f.ForecastPnL.Value != 0)
                ? f.ForecastPnL.Value
                : (f.ContractRevenue - (f.ActualCostCumulative > 0 ? f.ActualCostCumulative : f.BudgetCost)));
        }

        decimal revenueGrowth = compareRevenue > 0
            ? Math.Round(((revenue - compareRevenue) / compareRevenue) * 100, 1)
            : 0;

        decimal pnlGrowth = comparePnl > 0
            ? Math.Round(((pnl - comparePnl) / comparePnl) * 100, 1)
            : 0;

        decimal costRatio = revenue > 0
            ? Math.Round((cost / revenue) * 100, 1)
            : 0;

        decimal netMargin = revenue > 0
            ? Math.Round((pnl / revenue) * 100, 1)
            : 0;

        const decimal annualTargetMargin = 32.0m;
        decimal exceedTargetPoints = revenue > 0
            ? Math.Round(netMargin - annualTargetMargin, 1)
            : 0;

        decimal grossProfit = revenue > cost ? Math.Round(revenue - cost, 2) : 0;
        decimal operatingCost = 0;
        decimal netProfit = pnl;

        // 3. Financial trend data points
        var monthlyTrend = await GenerateTrendPointsAsync(period, cancellationToken);

        // 4. KPI cards summary
        var totalActiveProjects = await context.Projects
            .CountAsync(p => p.Status == nameof(ProjectStatus.IN_PROGRESS), cancellationToken);

        var onScheduleProjects = await context.Projects
            .CountAsync(p => p.ScheduleStatus == nameof(ScheduleStatus.ON_TRACK), cancellationToken);

        var projectsAdded = await context.Projects
            .CountAsync(p => p.StartDate >= period.FromDate && p.StartDate <= period.ToDate && p.DeletedAt == null, cancellationToken);

        var totalSaasProducts = await context.Products.CountAsync(cancellationToken);
        var revenueSaasProducts = await context.ProjectProducts
            .Where(pp => pp.Project.DeletedAt == null)
            .Select(pp => pp.ProductId)
            .Distinct()
            .CountAsync(cancellationToken);

        // Calculate SaaS revenue growth compared to comparison period
        var currentSaasFinances = await context.ProjectProducts
            .Where(pp => pp.Project.DeletedAt == null)
            .SelectMany(pp => pp.Project.Finances.Where(f => f.RecordedAt >= fromUtc && f.RecordedAt <= toUtc))
            .ToListAsync(cancellationToken);

        var currentSaasRevenue = currentSaasFinances
            .GroupBy(f => f.ProjectId)
            .Select(g => g.OrderByDescending(f => f.RecordedAt).First())
            .Sum(f => f.ContractRevenue);

        var compareSaasFinances = await context.ProjectProducts
            .Where(pp => pp.Project.DeletedAt == null)
            .SelectMany(pp => pp.Project.Finances.Where(f => f.RecordedAt >= compareFromUtc && f.RecordedAt <= compareToUtc))
            .ToListAsync(cancellationToken);

        var compareSaasRevenue = compareSaasFinances
            .GroupBy(f => f.ProjectId)
            .Select(g => g.OrderByDescending(f => f.RecordedAt).First())
            .Sum(f => f.ContractRevenue);

        decimal saasGrowthPercent = 0;
        if (compareSaasRevenue > 0)
        {
            saasGrowthPercent = Math.Round(((currentSaasRevenue - compareSaasRevenue) / compareSaasRevenue) * 100, 1);
        }
        else if (currentSaasRevenue > 0)
        {
            saasGrowthPercent = 100m;
        }

        var totalPartners = await context.Partners.CountAsync(cancellationToken);
        var newPartnersInPeriod = await context.Partners
            .CountAsync(p => p.CreatedAt >= fromUtc && p.CreatedAt <= toUtc, cancellationToken);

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
                Revenue = revenue,
                RevenueGrowthPercent = revenueGrowth,
                Cost = cost,
                CostRatioPercent = costRatio,
                PnL = pnl,
                PnlGrowthPercent = pnlGrowth,
                Currency = "VND"
            },
            ProfitMargin = new ProfitMarginDto
            {
                NetMarginPercent = netMargin,
                AnnualTargetMarginPercent = annualTargetMargin,
                ExceedTargetPoints = exceedTargetPoints,
                GrossProfit = grossProfit,
                OperatingCost = operatingCost,
                NetProfit = netProfit,
                Currency = "VND"
            },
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
            }
        };
    }

    public async Task<ExecutivePortfolioResponse> GetPortfolioAsync(
        ExecutiveDashboardFilterRequest filter,
        CancellationToken cancellationToken = default)
    {
        var period = ResolvePeriod(filter);
        var fromUtc = period.FromDate.ToDateTime(TimeOnly.MinValue, DateTimeKind.Utc);
        var toUtc = period.ToDate.ToDateTime(TimeOnly.MaxValue, DateTimeKind.Utc);
        var compareFromUtc = period.CompareFromDate.ToDateTime(TimeOnly.MinValue, DateTimeKind.Utc);
        var compareToUtc = period.CompareToDate.ToDateTime(TimeOnly.MaxValue, DateTimeKind.Utc);

        // 1. Retrieve projects portfolio
        var projects = await context.Projects
            .AsNoTracking()
            .Include(p => p.ProjectIndustries)
                .ThenInclude(pi => pi.Industry)
            .Include(p => p.Finances)
            .Where(p => p.StartDate >= period.FromDate && p.StartDate <= period.ToDate && p.DeletedAt == null)
            .OrderByDescending(p => p.StartDate)
            .Take(30)
            .ToListAsync(cancellationToken);

        var projectItems = projects.Select(p =>
        {
            var latestFinance = p.Finances.OrderByDescending(f => f.RecordedAt).FirstOrDefault();
            var industryNames = p.ProjectIndustries
                .Select(pi => pi.Industry?.Name)
                .Where(n => !string.IsNullOrWhiteSpace(n))
                .ToList();
            var industryName = industryNames.Count > 0 ? string.Join(", ", industryNames) : string.Empty;

            return new ProjectPortfolioItemDto
            {
                Id = p.Id,
                Code = p.Code,
                Name = p.Name,
                IndustryName = industryName,
                ContractRevenue = latestFinance?.ContractRevenue ?? 0,
                ProgressPercent = p.ProgressPercent,
                ScheduleStatus = string.IsNullOrWhiteSpace(p.ScheduleStatus) ? nameof(ScheduleStatus.NOT_ASSESSED) : p.ScheduleStatus,
                Status = string.IsNullOrWhiteSpace(p.Status) ? nameof(ProjectStatus.PLANNED) : p.Status
            };
        }).ToList();

        decimal pipelineRevenue = projectItems.Sum(p => p.ContractRevenue);
        decimal acceptedRevenue = projects
            .Where(p => p.Status == nameof(ProjectStatus.ACCEPTED))
            .Sum(p => p.Finances.OrderByDescending(f => f.RecordedAt).FirstOrDefault()?.ContractRevenue ?? 0);

        int atRiskCount = projectItems.Count(p => p.ScheduleStatus == nameof(ScheduleStatus.AT_RISK));
        int delayedCount = projectItems.Count(p => p.ScheduleStatus == nameof(ScheduleStatus.DELAYED));
        int onTrackCount = projectItems.Count(p => p.ScheduleStatus == nameof(ScheduleStatus.ON_TRACK));
        int notAssessedCount = projectItems.Count(p => p.ScheduleStatus == nameof(ScheduleStatus.NOT_ASSESSED));
        int highRiskCount = atRiskCount + delayedCount;

        int totalProjectCount = await context.Projects
            .CountAsync(p => p.StartDate >= period.FromDate && p.StartDate <= period.ToDate && p.DeletedAt == null, cancellationToken);

        // 2. Retrieve SaaS products performance
        var products = await context.Products
            .AsNoTracking()
            .Include(p => p.ProjectProducts)
                .ThenInclude(pp => pp.Project)
                    .ThenInclude(proj => proj.Finances)
            .Take(20)
            .ToListAsync(cancellationToken);

        var saasItems = products.Select(prod =>
        {
            var linkedProjects = prod.ProjectProducts
                .Select(pp => pp.Project)
                .Where(p => p != null)
                .GroupBy(p => p.Id)
                .Select(g => g.First())
                .ToList();

            var arr = linkedProjects
                .Select(p => p.Finances.OrderByDescending(f => f.RecordedAt).FirstOrDefault())
                .Where(f => f != null)
                .Sum(f => f!.ContractRevenue);

            var currentArr = linkedProjects
                .Select(p => p.Finances
                    .Where(f => f.RecordedAt >= fromUtc && f.RecordedAt <= toUtc)
                    .OrderByDescending(f => f.RecordedAt)
                    .FirstOrDefault())
                .Where(f => f != null)
                .Sum(f => f!.ContractRevenue);

            var compareArr = linkedProjects
                .Select(p => p.Finances
                    .Where(f => f.RecordedAt >= compareFromUtc && f.RecordedAt <= compareToUtc)
                    .OrderByDescending(f => f.RecordedAt)
                    .FirstOrDefault())
                .Where(f => f != null)
                .Sum(f => f!.ContractRevenue);

            decimal growth = compareArr > 0
                ? Math.Round(((currentArr - compareArr) / compareArr) * 100, 1)
                : (currentArr > 0 ? 100m : 0m);

            return new SaasProductItemDto
            {
                Id = prod.Id,
                Code = prod.Code,
                Name = prod.Name,
                Arr = arr,
                CustomerCount = linkedProjects.Count,
                GrowthPercent = growth
            };
        }).ToList();

        // 3. Retrieve featured ecosystem partners
        var partners = await context.Partners
            .AsNoTracking()
            .Include(p => p.ProjectPartners)
                .ThenInclude(pp => pp.Project)
            .OrderByDescending(p => p.ProjectPartners.Count(pp => pp.Project.DeletedAt == null))
            .Take(10)
            .ToListAsync(cancellationToken);

        var partnerItems = partners.Select(p => new FeaturedPartnerDto
        {
            Id = p.Id,
            Code = p.Code,
            Name = p.Name,
            PartnerType = p.PartnerType ?? string.Empty,
            LinkedProjectCount = p.ProjectPartners.Count(pp => pp.Project != null && pp.Project.DeletedAt == null)
        }).ToList();

        // 4. Ecosystem coverage ratio
        var totalIndustries = await context.Industries.CountAsync(cancellationToken);
        var coveredIndustries = totalIndustries > 0
            ? await context.ProjectPartners
                .Where(pp => pp.Project.DeletedAt == null)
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
                AcceptedRevenue = acceptedRevenue,
                AtRiskCount = atRiskCount,
                DelayedCount = delayedCount,
                OnTrackCount = onTrackCount,
                NotAssessedCount = notAssessedCount,
                HighRiskCount = highRiskCount,
                TotalProjectCount = totalProjectCount,
                Currency = "VND"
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

    private async Task<List<FinancialTrendPointDto>> GenerateTrendPointsAsync(
        ResolvedPeriod period,
        CancellationToken cancellationToken)
    {
        var points = new List<FinancialTrendPointDto>();
        List<(int Year, int Month)> targetMonths = [];

        if (period.PeriodType == nameof(DashboardPeriodType.Year))
        {
            // Trả đủ 12 tháng từ T1 -> T12 của năm đó
            int year = period.ToDate.Year;
            for (int m = 1; m <= 12; m++)
            {
                targetMonths.Add((year, m));
            }
        }
        else if (period.PeriodType == nameof(DashboardPeriodType.Quarter))
        {
            // Trả đúng các tháng của Quý đó (Q1: 1..3; Q2: 4..6; Q3: 7..9; Q4: 10..12)
            int qYear = period.FromDate.Year;
            for (int m = period.FromDate.Month; m <= period.ToDate.Month; m++)
            {
                targetMonths.Add((qYear, m));
            }
        }
        else if (period.PeriodType == nameof(DashboardPeriodType.Month))
        {
            // Đúng 1 cột duy nhất của tháng đang lọc
            targetMonths.Add((period.ToDate.Year, period.ToDate.Month));
        }
        else
        {
            // Custom hoặc Day: lấy tất cả các tháng nằm trong khoảng FromDate -> ToDate
            var cur = new DateOnly(period.FromDate.Year, period.FromDate.Month, 1);
            while (cur <= period.ToDate)
            {
                targetMonths.Add((cur.Year, cur.Month));
                cur = cur.AddMonths(1);
            }
        }

        if (targetMonths.Count == 0)
        {
            return points;
        }

        // Truy vấn 1 lần duy nhất cho toàn bộ khoảng thời gian
        var firstMonth = targetMonths.First();
        var lastMonth = targetMonths.Last();
        var minDate = new DateOnly(firstMonth.Year, firstMonth.Month, 1).ToDateTime(TimeOnly.MinValue, DateTimeKind.Utc);
        var maxDate = new DateOnly(lastMonth.Year, lastMonth.Month, DateTime.DaysInMonth(lastMonth.Year, lastMonth.Month)).ToDateTime(TimeOnly.MaxValue, DateTimeKind.Utc);

        var allFinances = await context.ProjectFinances
            .AsNoTracking()
            .Where(f => f.RecordedAt >= minDate && f.RecordedAt <= maxDate && f.Project.DeletedAt == null)
            .ToListAsync(cancellationToken);

        foreach (var (year, month) in targetMonths)
        {
            var mStart = new DateOnly(year, month, 1).ToDateTime(TimeOnly.MinValue, DateTimeKind.Utc);
            var mEnd = new DateOnly(year, month, DateTime.DaysInMonth(year, month)).ToDateTime(TimeOnly.MaxValue, DateTimeKind.Utc);

            var latestMonthFinances = allFinances
                .Where(f => f.RecordedAt >= mStart && f.RecordedAt <= mEnd)
                .GroupBy(f => f.ProjectId)
                .Select(g => g.OrderByDescending(f => f.RecordedAt).First())
                .ToList();

            decimal mRev = latestMonthFinances.Sum(f => f.ContractRevenue);
            decimal mCost = latestMonthFinances.Sum(f => f.ActualCostCumulative > 0 ? f.ActualCostCumulative : f.BudgetCost);
            decimal mPnl = latestMonthFinances.Sum(f => (f.ForecastPnL.HasValue && f.ForecastPnL.Value != 0)
                ? f.ForecastPnL.Value
                : (f.ContractRevenue - (f.ActualCostCumulative > 0 ? f.ActualCostCumulative : f.BudgetCost)));

            points.Add(new FinancialTrendPointDto
            {
                Label = $"T{month}",
                Revenue = mRev,
                Cost = mCost,
                PnL = mPnl
            });
        }

        return points;
    }

    private static ResolvedPeriod ResolvePeriod(ExecutiveDashboardFilterRequest filter)
    {
        DateOnly fromDate;
        DateOnly toDate;
        DateOnly compareFromDate;
        DateOnly compareToDate;
        string displayText;

        var now = DateTime.UtcNow;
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
                int year = filter.Year ?? (filter.ToDate?.Year ?? now.Year);
                int quarter = Math.Clamp(filter.Quarter ?? (filter.ToDate.HasValue
                    ? (filter.ToDate.Value.Month - 1) / 3 + 1
                    : (now.Month - 1) / 3 + 1), 1, 4);

                int startMonth = (quarter - 1) * 3 + 1;
                int endMonth = startMonth + 2;

                fromDate = new DateOnly(year, startMonth, 1);
                toDate = new DateOnly(year, endMonth, DateTime.DaysInMonth(year, endMonth));
                compareFromDate = fromDate.AddYears(-1);
                compareToDate = toDate.AddYears(-1);
                displayText = $"Quý {quarter}/{year}";
                break;
            }

            case DashboardPeriodType.Year:
            {
                int year = filter.Year ?? (filter.ToDate?.Year ?? now.Year);
                fromDate = new DateOnly(year, 1, 1);
                toDate = new DateOnly(year, 12, 31);
                compareFromDate = fromDate.AddYears(-1);
                compareToDate = toDate.AddYears(-1);
                displayText = $"Năm {year}";
                break;
            }

            case DashboardPeriodType.Custom:
            {
                toDate = filter.ToDate ?? today;
                fromDate = filter.FromDate ?? toDate.AddDays(-30);

                int daysSpan = toDate.DayNumber - fromDate.DayNumber + 1;
                compareFromDate = fromDate.AddDays(-daysSpan);
                compareToDate = toDate.AddDays(-daysSpan);
                displayText = $"{fromDate:dd/MM/yyyy} - {toDate:dd/MM/yyyy}";
                break;
            }

            case DashboardPeriodType.Month:
            default:
            {
                int year = filter.Year ?? (filter.ToDate?.Year ?? now.Year);
                int month = Math.Clamp(filter.Month ?? (filter.ToDate?.Month ?? now.Month), 1, 12);

                fromDate = new DateOnly(year, month, 1);
                toDate = new DateOnly(year, month, DateTime.DaysInMonth(year, month));

                compareFromDate = new DateOnly(year - 1, month, 1);
                compareToDate = new DateOnly(year - 1, month, DateTime.DaysInMonth(year - 1, month));
                displayText = $"Tháng {month:D2}/{year}";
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
