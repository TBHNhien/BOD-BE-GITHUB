using Application.Common.Extensions;
using Application.Handlers.CompanyExpenses.DTOs;
using Application.Interfaces.Repositories.Business;
using Domain.Entities.Business;
using Domain.Enums;

namespace Application.Handlers.Projects.Services;

public sealed record MonthlySuggestedCost(
    DateOnly PeriodStart,
    int ActiveProjectCount,
    int ProjectActiveDays,
    int TotalActiveDays,
    decimal? InfraCloudCompanyExpense,
    decimal? OperationsCompanyExpense,
    decimal? InfraCloudSuggested,
    decimal? OperationsSuggested);

public sealed record ProjectSuggestedCost(
    DateOnly? PeriodFrom,
    DateOnly? PeriodTo,
    int ActiveMonthCount,
    int? LatestActiveProjectCount,
    decimal? InfraCloudSuggested,
    decimal? OperationsSuggested,
    IReadOnlyList<MonthlySuggestedCost> MonthlyBreakdown)
{
    public static readonly ProjectSuggestedCost Empty = new(null, null, 0, null, null, null, []);

    public static DateOnly MonthStart(DateOnly date) => new(date.Year, date.Month, 1);

    public static decimal? ComputeProRataSuggestedAmount(
        decimal? companyExpenseAmount,
        int projectActiveDays,
        int totalActiveDays)
    {
        if (!companyExpenseAmount.HasValue)
            return null;

        if (totalActiveDays <= 0 || projectActiveDays <= 0)
            return 0m;

        return Math.Round(
            companyExpenseAmount.Value * projectActiveDays / totalActiveDays,
            2,
            MidpointRounding.AwayFromZero);
    }
}

public sealed record ActiveProjectCandidate(
    string Status,
    DateOnly? ActualStartDate,
    DateOnly? StartDate,
    DateOnly? ActualEndDate);

public sealed class ProjectSuggestedCostContext
{
    private sealed record MonthlyPoolStats(
        int ActiveProjectCount,
        int TotalActiveDays,
        decimal? InfraCloudCompanyExpense,
        decimal? OperationsCompanyExpense);

    private readonly IReadOnlyDictionary<DateOnly, decimal> infraExpenseByMonth;
    private readonly IReadOnlyDictionary<DateOnly, decimal> opsExpenseByMonth;
    private readonly IReadOnlyList<ActiveProjectCandidate> candidateProjects;
    private readonly Dictionary<(DateOnly MonthStart, DateOnly EffectiveMonthEnd), MonthlyPoolStats> poolCache = [];

    public ProjectSuggestedCostContext(
        IReadOnlyDictionary<DateOnly, decimal> infraExpenseByMonth,
        IReadOnlyDictionary<DateOnly, decimal> opsExpenseByMonth,
        IReadOnlyList<ActiveProjectCandidate> candidateProjects)
    {
        this.infraExpenseByMonth = infraExpenseByMonth;
        this.opsExpenseByMonth = opsExpenseByMonth;
        this.candidateProjects = candidateProjects;
    }

    private MonthlyPoolStats GetMonthPool(DateOnly monthDate, DateOnly cutoffDate)
    {
        var monthStart = ProjectSuggestedCost.MonthStart(monthDate);
        var monthEnd = new DateOnly(monthStart.Year, monthStart.Month, DateTime.DaysInMonth(monthStart.Year, monthStart.Month));
        var effectiveMonthEnd = cutoffDate < monthEnd ? cutoffDate : monthEnd;
        var key = (monthStart, effectiveMonthEnd);

        if (poolCache.TryGetValue(key, out var cached))
            return cached;

        var activeProjectCount = 0;
        var totalActiveDays = 0;

        foreach (var candidate in candidateProjects)
        {
            var days = ProjectReportingScope.ActiveDaysInMonth(
                candidate.Status,
                candidate.ActualStartDate,
                candidate.StartDate,
                candidate.ActualEndDate,
                monthStart,
                effectiveMonthEnd);

            if (days > 0)
            {
                activeProjectCount++;
                totalActiveDays += days;
            }
        }

        decimal? infraExpense = infraExpenseByMonth.TryGetValue(monthStart, out var infraVal) ? infraVal : null;
        decimal? opsExpense = opsExpenseByMonth.TryGetValue(monthStart, out var opsVal) ? opsVal : null;

        var stats = new MonthlyPoolStats(activeProjectCount, totalActiveDays, infraExpense, opsExpense);
        poolCache[key] = stats;
        return stats;
    }

    /// <summary>
    /// Computes cumulative suggested cost for a specific project across its active months
    /// from (ActualStartDate ?? StartDate) through min(ActualEndDate, asOfDate), pro-rated by active days.
    /// Formula: sum over active months M of (CompanyExpense(M) * projectActiveDays(M) / totalActiveDays(M)).
    /// </summary>
    public ProjectSuggestedCost ResolveForProject(Project project, DateOnly asOfDate)
    {
        if (!(ProjectReportingScope.IsRegularProject(project) || ProjectReportingScope.IsDigitalTransformation(project)))
            return ProjectSuggestedCost.Empty;

        if (string.Equals(project.Status, "CANCELLED", StringComparison.OrdinalIgnoreCase)
            || string.Equals(project.Status, "PLANNED", StringComparison.OrdinalIgnoreCase))
            return ProjectSuggestedCost.Empty;

        var effectiveStart = project.ActualStartDate ?? project.StartDate;
        var spanEnd = project.ActualEndDate.HasValue && project.ActualEndDate.Value < asOfDate
            ? project.ActualEndDate.Value
            : asOfDate;

        if (!effectiveStart.HasValue || effectiveStart.Value > spanEnd)
            return ProjectSuggestedCost.Empty;

        var firstMonth = ProjectSuggestedCost.MonthStart(effectiveStart.Value);
        var lastMonth = ProjectSuggestedCost.MonthStart(spanEnd);

        var breakdown = new List<MonthlySuggestedCost>();
        decimal? infraTotal = null;
        decimal? opsTotal = null;

        for (var cursor = firstMonth; cursor <= lastMonth; cursor = cursor.AddMonths(1))
        {
            var projectDays = ProjectReportingScope.ActiveDaysInMonth(
                project.Status,
                project.ActualStartDate,
                project.StartDate,
                project.ActualEndDate,
                cursor,
                asOfDate);

            if (projectDays <= 0)
                continue;

            var pool = GetMonthPool(cursor, asOfDate);
            var infraSuggested = ProjectSuggestedCost.ComputeProRataSuggestedAmount(
                pool.InfraCloudCompanyExpense, projectDays, pool.TotalActiveDays);
            var opsSuggested = ProjectSuggestedCost.ComputeProRataSuggestedAmount(
                pool.OperationsCompanyExpense, projectDays, pool.TotalActiveDays);

            breakdown.Add(new MonthlySuggestedCost(
                PeriodStart: cursor,
                ActiveProjectCount: pool.ActiveProjectCount,
                ProjectActiveDays: projectDays,
                TotalActiveDays: pool.TotalActiveDays,
                InfraCloudCompanyExpense: pool.InfraCloudCompanyExpense,
                OperationsCompanyExpense: pool.OperationsCompanyExpense,
                InfraCloudSuggested: infraSuggested,
                OperationsSuggested: opsSuggested));

            if (infraSuggested.HasValue)
                infraTotal = (infraTotal ?? 0m) + infraSuggested.Value;

            if (opsSuggested.HasValue)
                opsTotal = (opsTotal ?? 0m) + opsSuggested.Value;
        }

        if (breakdown.Count == 0)
            return ProjectSuggestedCost.Empty;

        return new ProjectSuggestedCost(
            PeriodFrom: breakdown[0].PeriodStart,
            PeriodTo: breakdown[^1].PeriodStart,
            ActiveMonthCount: breakdown.Count,
            LatestActiveProjectCount: breakdown[^1].ActiveProjectCount,
            InfraCloudSuggested: infraTotal,
            OperationsSuggested: opsTotal,
            MonthlyBreakdown: breakdown);
    }
}

public class ProjectSuggestedCostService(
    ICompanyExpenseRepository companyExpenseRepository,
    ICompanyExpenseCategoryRepository companyExpenseCategoryRepository,
    IProjectRepository projectRepository)
{
    public const string InfraCloudCompanyCategoryCode = "INFRASTRUCTURE_CLOUD";
    public const string OperationsCompanyCategoryCode = "OPERATIONS";

    public async Task<ProjectSuggestedCostContext> LoadContextAsync(DateOnly maxCutoff, CancellationToken ct)
    {
        var maxMonth = ProjectSuggestedCost.MonthStart(maxCutoff);

        var categories = await companyExpenseCategoryRepository.GetForReportingAsync(ct);
        var infraCategoryIds = categories
            .Where(c => string.Equals(c.Code, InfraCloudCompanyCategoryCode, StringComparison.OrdinalIgnoreCase))
            .Select(c => c.Id)
            .ToHashSet();
        var opsCategoryIds = categories
            .Where(c => string.Equals(c.Code, OperationsCompanyCategoryCode, StringComparison.OrdinalIgnoreCase))
            .Select(c => c.Id)
            .ToHashSet();

        var trackedCategoryIds = infraCategoryIds.Union(opsCategoryIds).ToHashSet();

        var infraExpenseByMonth = new Dictionary<DateOnly, decimal>();
        var opsExpenseByMonth = new Dictionary<DateOnly, decimal>();

        if (trackedCategoryIds.Count > 0)
        {
            var expenses = await companyExpenseRepository.GetAllAsync(
                selector: x => new { x.PeriodStart, x.CategoryId, x.Amount },
                predicate: new CompanyExpenseFilter
                {
                    ToDate = maxMonth,
                    PeriodType = ExpensePeriodType.MONTH,
                    HasAmount = true
                }.GetPredicate(),
                asNoTracking: true,
                cancellationToken: ct);

            foreach (var expense in expenses)
            {
                if (!expense.Amount.HasValue || !trackedCategoryIds.Contains(expense.CategoryId))
                    continue;

                var monthKey = ProjectSuggestedCost.MonthStart(expense.PeriodStart);
                if (monthKey > maxMonth)
                    continue;

                if (infraCategoryIds.Contains(expense.CategoryId))
                    infraExpenseByMonth[monthKey] = infraExpenseByMonth.GetValueOrDefault(monthKey) + expense.Amount.Value;

                if (opsCategoryIds.Contains(expense.CategoryId))
                    opsExpenseByMonth[monthKey] = opsExpenseByMonth.GetValueOrDefault(monthKey) + expense.Amount.Value;
            }
        }

        var candidateProjects = await projectRepository.GetAllAsync(
            selector: p => new ActiveProjectCandidate(p.Status, p.ActualStartDate, p.StartDate, p.ActualEndDate),
            predicate: ProjectReportingScope.DashboardSegment(null)
                .AndAlso(p => p.Status != "CANCELLED" && p.Status != "PLANNED" && (p.ActualStartDate != null || p.StartDate != null)),
            asNoTracking: true,
            cancellationToken: ct);

        return new ProjectSuggestedCostContext(infraExpenseByMonth, opsExpenseByMonth, candidateProjects);
    }

    public async Task<ProjectSuggestedCost> GetForProjectAsync(Project project, DateOnly asOfDate, CancellationToken ct)
    {
        var context = await LoadContextAsync(asOfDate, ct);
        return context.ResolveForProject(project, asOfDate);
    }
}
