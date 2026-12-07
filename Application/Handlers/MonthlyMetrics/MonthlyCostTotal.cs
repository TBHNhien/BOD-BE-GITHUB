using Application.Handlers.MonthlyMetrics.DTOs;
using Domain.Enums;

namespace Application.Handlers.MonthlyMetrics;

/// <summary>
/// The company-wide cost of a month is never typed in. It is derived on read as the four cost-of-goods figures of
/// the FINANCE sheet plus the company expenses booked for that month, and is returned as the FINANCE value
/// <see cref="Code"/> so a dashboard reads one figure per month. It is not in the catalog and is never stored.
/// </summary>
public static class MonthlyCostTotal
{
    public const string Code = "costTotal";

    private static readonly string[] CogsCodes = ["cogsProject", "cogsSaas", "cogsService", "cogsOther"];

    /// <summary>
    /// Sets or clears <see cref="Code"/> on the FINANCE sheet of every month, adding an empty FINANCE sheet for a
    /// month that only has company expenses. A month with neither cost of goods nor expenses has no cost figure,
    /// which also drops any value left in the database by an older release.
    /// </summary>
    public static void Apply(List<MonthlyMetricSheetResponse> sheets, IReadOnlyDictionary<DateOnly, decimal> expenseByMonth)
    {
        var financeByMonth = sheets
            .Where(x => x.Section == MonthlyMetricSection.FINANCE)
            .ToDictionary(x => x.PeriodStart);

        foreach (var month in financeByMonth.Keys.Union(expenseByMonth.Keys).ToList())
        {
            if (!financeByMonth.TryGetValue(month, out var finance))
            {
                finance = MonthlyMetricSheetResponse.Empty(month, MonthlyMetricSection.FINANCE);
                sheets.Add(finance);
            }

            var cogs = CogsCodes.Where(finance.Values.ContainsKey).Select(code => finance.Values[code]).ToList();
            var hasExpense = expenseByMonth.TryGetValue(month, out var expense);
            if (cogs.Count == 0 && !hasExpense)
                finance.Values.Remove(Code);
            else
                finance.Values[Code] = cogs.Sum() + (hasExpense ? expense : 0m);
        }

        sheets.Sort((a, b) =>
            a.PeriodStart != b.PeriodStart ? a.PeriodStart.CompareTo(b.PeriodStart) : a.Section.CompareTo(b.Section));
    }
}
