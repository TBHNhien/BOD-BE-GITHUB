using Application.Common.Extensions;
using Application.Handlers.CompanyExpenses.DTOs;
using Application.Interfaces.Repositories.Business;
using Domain.Entities.Business;
using Domain.Enums;

namespace Application.Handlers.Projects.Services;

public sealed record MonthlySuggestedCost(
    DateOnly PeriodStart,
    int ActiveProjectCount,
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

    public static decimal? ComputeSuggestedAmount(decimal? companyExpenseAmount, int activeProjectCount)
    {
        if (!companyExpenseAmount.HasValue)
            return null;

        if (activeProjectCount <= 0)
            return 0m;

        return Math.Round(companyExpenseAmount.Value / activeProjectCount, 2, MidpointRounding.AwayFromZero);
    }
}

public sealed record ActiveProjectCandidate(
    string Status,
    DateOnly? ActualStartDate,
    DateOnly? StartDate,
    DateOnly? ActualEndDate);

public sealed class ProjectSuggestedCostContext
{
    private readonly IReadOnlyDictionary<DateOnly, decimal> infraExpenseByMonth;
    private readonly IReadOnlyDictionary<DateOnly, decimal> opsExpenseByMonth;
    private readonly IReadOnlyList<ActiveProjectCandidate> candidateProjects;
    private readonly Dictionary<DateOnly, MonthlySuggestedCost> monthCache = [];

    public ProjectSuggestedCostContext(
        IReadOnlyDictionary<DateOnly, decimal> infraExpenseByMonth,
        IReadOnlyDictionary<DateOnly, decimal> opsExpenseByMonth,
        IReadOnlyList<ActiveProjectCandidate> candidateProjects)
    {
        this.infraExpenseByMonth = infraExpenseByMonth;
        this.opsExpenseByMonth = opsExpenseByMonth;
        this.candidateProjects = candidateProjects;
    }

    public MonthlySuggestedCost GetForMonth(DateOnly date)
    {
        var month = ProjectSuggestedCost.MonthStart(date);
        if (monthCache.TryGetValue(month, out var cached))
            return cached;

        var activeCount = candidateProjects.Count(p =>
            ProjectReportingScope.IsActiveStatusAndPeriodInMonth(
                p.Status, p.ActualStartDate, p.StartDate, p.ActualEndDate, month));

        decimal? infraExpense = infraExpenseByMonth.TryGetValue(month, out var infraVal) ? infraVal : null;
        decimal? opsExpense = opsExpenseByMonth.TryGetValue(month, out var opsVal) ? opsVal : null;

        var entry = new MonthlySuggestedCost(
            PeriodStart: month,
            ActiveProjectCount: activeCount,
            InfraCloudCompanyExpense: infraExpense,
            OperationsCompanyExpense: opsExpense,
            InfraCloudSuggested: ProjectSuggestedCost.ComputeSuggestedAmount(infraExpense, activeCount),
            OperationsSuggested: ProjectSuggestedCost.ComputeSuggestedAmount(opsExpense, activeCount));

        monthCache[month] = entry;
        return entry;
    }

    /// <summary>
    /// Computes cumulative suggested cost for a specific project across its active months
    /// from (ActualStartDate ?? StartDate) through min(ActualEndDate, asOfDate).
    /// Formula: sum over active months M of (CompanyExpense(M) / ActiveProjectCount(M)).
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

        DateOnly firstMonth;
        DateOnly lastMonth;
        if (effectiveStart.HasValue)
        {
            if (effectiveStart.Value > spanEnd)
                return ProjectSuggestedCost.Empty;

            firstMonth = ProjectSuggestedCost.MonthStart(effectiveStart.Value);
            lastMonth = ProjectSuggestedCost.MonthStart(spanEnd);
        }
        else
        {
            firstMonth = ProjectSuggestedCost.MonthStart(spanEnd);
            lastMonth = firstMonth;
        }

        var breakdown = new List<MonthlySuggestedCost>();
        decimal? infraTotal = null;
        decimal? opsTotal = null;

        for (var cursor = firstMonth; cursor <= lastMonth; cursor = cursor.AddMonths(1))
        {
            var monthly = GetForMonth(cursor);
            breakdown.Add(monthly);

            if (monthly.InfraCloudSuggested.HasValue)
                infraTotal = (infraTotal ?? 0m) + monthly.InfraCloudSuggested.Value;

            if (monthly.OperationsSuggested.HasValue)
                opsTotal = (opsTotal ?? 0m) + monthly.OperationsSuggested.Value;
        }

        return new ProjectSuggestedCost(
            PeriodFrom: firstMonth,
            PeriodTo: lastMonth,
            ActiveMonthCount: breakdown.Count,
            LatestActiveProjectCount: breakdown.Count > 0 ? breakdown[^1].ActiveProjectCount : null,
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
                .AndAlso(p => p.Status != "CANCELLED" && p.Status != "PLANNED"),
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
