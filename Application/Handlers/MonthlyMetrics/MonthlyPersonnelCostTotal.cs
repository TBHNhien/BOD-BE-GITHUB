using Application.Handlers.CompanyExpenses.DTOs;
using Application.Handlers.MonthlyMetrics.DTOs;
using Application.Interfaces.Repositories.Business;
using Domain.Enums;

namespace Application.Handlers.MonthlyMetrics;

/// <summary>
/// The total personnel cost of a month is never typed in. It is the monthly company expense booked under
/// category <see cref="CategoryCode"/>, returned as the PERSONNEL_COST value <see cref="Code"/> so HR screens
/// read one authoritative total per month. It is not in the catalog and is never stored.
/// </summary>
public static class MonthlyPersonnelCostTotal
{
    public const string Code = "personnelCostTotal";
    public const string CategoryCode = "PERSONNEL";

    /// <summary>
    /// Sets or clears <see cref="Code"/> on the PERSONNEL_COST sheet of every month, adding an empty PERSONNEL_COST
    /// sheet for a month that only has personnel company expenses. A month without a personnel expense has no
    /// <see cref="Code"/> entry, distinguishing "not entered" from 0.
    /// </summary>
    public static void Apply(
        List<MonthlyMetricSheetResponse> sheets,
        IReadOnlyDictionary<DateOnly, decimal> personnelExpenseByMonth)
    {
        var personnelByMonth = sheets
            .Where(x => x.Section == MonthlyMetricSection.PERSONNEL_COST)
            .ToDictionary(x => x.PeriodStart);

        foreach (var month in personnelByMonth.Keys.Union(personnelExpenseByMonth.Keys).ToList())
        {
            if (!personnelByMonth.TryGetValue(month, out var sheet))
            {
                sheet = MonthlyMetricSheetResponse.Empty(month, MonthlyMetricSection.PERSONNEL_COST);
                sheets.Add(sheet);
            }

            if (personnelExpenseByMonth.TryGetValue(month, out var expense))
                sheet.Values[Code] = expense;
            else
                sheet.Values.Remove(Code);
        }

        sheets.Sort((a, b) =>
            a.PeriodStart != b.PeriodStart ? a.PeriodStart.CompareTo(b.PeriodStart) : a.Section.CompareTo(b.Section));
    }

    public static async Task<HashSet<ulong>> GetPersonnelCategoryIdsAsync(
        ICompanyExpenseCategoryRepository categoryRepository,
        CancellationToken cancellationToken)
    {
        var categories = await categoryRepository.GetForReportingAsync(cancellationToken);
        return categories
            .Where(c => string.Equals(c.Code, CategoryCode, StringComparison.OrdinalIgnoreCase))
            .Select(c => c.Id)
            .ToHashSet();
    }

    public static async Task<Dictionary<DateOnly, decimal>> LoadByMonthAsync(
        ICompanyExpenseRepository expenseRepository,
        ICompanyExpenseCategoryRepository categoryRepository,
        DateOnly from,
        DateOnly to,
        CancellationToken cancellationToken)
    {
        var categoryIds = await GetPersonnelCategoryIdsAsync(categoryRepository, cancellationToken);
        if (categoryIds.Count == 0)
            return [];

        var expenses = await expenseRepository.GetAllAsync(
            selector: x => new { x.PeriodStart, x.CategoryId, x.Amount },
            predicate: new CompanyExpenseFilter
            {
                FromDate = from,
                ToDate = to,
                PeriodType = ExpensePeriodType.MONTH,
                HasAmount = true
            }.GetPredicate(),
            asNoTracking: true,
            cancellationToken: cancellationToken);

        return expenses
            .Where(x => categoryIds.Contains(x.CategoryId))
            .GroupBy(x => x.PeriodStart)
            .ToDictionary(g => g.Key, g => g.Sum(x => x.Amount.GetValueOrDefault()));
    }
}
