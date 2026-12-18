using Application.Common.Extensions;
using Application.Handlers.CompanyExpenses.DTOs;
using Application.Interfaces.Repositories.Business;
using Domain.Enums;

namespace Application.Handlers.Projects.Services;

public sealed record ProjectSuggestedCost(
    DateOnly PeriodStart,
    int ActiveProjectCount,
    decimal? InfraCloudCompanyExpense,
    decimal? OperationsCompanyExpense,
    decimal? InfraCloudSuggested,
    decimal? OperationsSuggested)
{
    public static ProjectSuggestedCost Empty(DateOnly date) =>
        new(MonthStart(date), 0, null, null, null, null);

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

public class ProjectSuggestedCostService(
    ICompanyExpenseRepository companyExpenseRepository,
    ICompanyExpenseCategoryRepository companyExpenseCategoryRepository,
    IProjectRepository projectRepository)
{
    public const string InfraCloudCompanyCategoryCode = "INFRASTRUCTURE_CLOUD";
    public const string OperationsCompanyCategoryCode = "OPERATIONS";

    public async Task<ProjectSuggestedCost> GetForDateAsync(DateOnly date, CancellationToken ct)
    {
        var monthStart = ProjectSuggestedCost.MonthStart(date);
        var byMonth = await GetForMonthsAsync([monthStart], ct);
        return byMonth.TryGetValue(monthStart, out var result)
            ? result
            : ProjectSuggestedCost.Empty(monthStart);
    }

    public async Task<Dictionary<DateOnly, ProjectSuggestedCost>> GetForMonthsAsync(
        IEnumerable<DateOnly> dates,
        CancellationToken ct)
    {
        var months = dates
            .Select(ProjectSuggestedCost.MonthStart)
            .Distinct()
            .OrderBy(x => x)
            .ToList();

        if (months.Count == 0)
            return [];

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
        var monthSet = months.ToHashSet();

        var infraExpenseByMonth = new Dictionary<DateOnly, decimal>();
        var opsExpenseByMonth = new Dictionary<DateOnly, decimal>();

        if (trackedCategoryIds.Count > 0)
        {
            var expenses = await companyExpenseRepository.GetAllAsync(
                selector: x => new { x.PeriodStart, x.CategoryId, x.Amount },
                predicate: new CompanyExpenseFilter
                {
                    FromDate = months[0],
                    ToDate = months[^1],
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
                if (!monthSet.Contains(monthKey))
                    continue;

                if (infraCategoryIds.Contains(expense.CategoryId))
                    infraExpenseByMonth[monthKey] = infraExpenseByMonth.GetValueOrDefault(monthKey) + expense.Amount.Value;

                if (opsCategoryIds.Contains(expense.CategoryId))
                    opsExpenseByMonth[monthKey] = opsExpenseByMonth.GetValueOrDefault(monthKey) + expense.Amount.Value;
            }
        }

        var candidateProjects = await projectRepository.GetAllAsync(
            selector: p => new { p.Status, p.ActualStartDate, p.StartDate, p.ActualEndDate },
            predicate: ProjectReportingScope.DashboardSegment(null)
                .AndAlso(p => p.Status != "CANCELLED" && p.Status != "PLANNED"),
            asNoTracking: true,
            cancellationToken: ct);

        var result = new Dictionary<DateOnly, ProjectSuggestedCost>(months.Count);
        foreach (var month in months)
        {
            var activeCount = candidateProjects.Count(p =>
                ProjectReportingScope.IsActiveStatusAndPeriodInMonth(
                    p.Status, p.ActualStartDate, p.StartDate, p.ActualEndDate, month));

            decimal? infraExpense = infraExpenseByMonth.TryGetValue(month, out var infraVal) ? infraVal : null;
            decimal? opsExpense = opsExpenseByMonth.TryGetValue(month, out var opsVal) ? opsVal : null;

            result[month] = new ProjectSuggestedCost(
                PeriodStart: month,
                ActiveProjectCount: activeCount,
                InfraCloudCompanyExpense: infraExpense,
                OperationsCompanyExpense: opsExpense,
                InfraCloudSuggested: ProjectSuggestedCost.ComputeSuggestedAmount(infraExpense, activeCount),
                OperationsSuggested: ProjectSuggestedCost.ComputeSuggestedAmount(opsExpense, activeCount));
        }

        return result;
    }
}
