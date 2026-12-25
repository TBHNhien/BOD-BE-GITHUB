using Application.Handlers.MonthlyMetrics.DTOs;
using Domain.Enums;

namespace Application.Handlers.MonthlyMetrics;

/// <summary>
/// Monthly corporate income tax is never typed in. It is computed from the month's revenue and company cost as
/// <c>max(0, (revenue - cost) * 20%)</c> and returned under FINANCE code <see cref="Code"/> so dashboards read one
/// authoritative figure per month without client-side fallback calculations. It is not in the catalog and is never stored.
/// </summary>
public static class MonthlyTaxAmount
{
    public const string Code = "taxAmount";
    public const decimal DefaultTaxRate = 0.2m;

    /// <summary>
    /// Sets or clears <see cref="Code"/> on the FINANCE sheet of every month based on <paramref name="revenueByMonth"/>
    /// and <paramref name="costByMonth"/>, dropping any legacy manually-entered value left in the database.
    /// </summary>
    public static void Apply(
        List<MonthlyMetricSheetResponse> sheets,
        IReadOnlyDictionary<DateOnly, decimal> revenueByMonth,
        IReadOnlyDictionary<DateOnly, decimal> costByMonth)
    {
        var financeByMonth = sheets
            .Where(x => x.Section == MonthlyMetricSection.FINANCE)
            .ToDictionary(x => x.PeriodStart);

        var allMonths = financeByMonth.Keys
            .Union(revenueByMonth.Keys)
            .Union(costByMonth.Keys)
            .ToList();

        foreach (var month in allMonths)
        {
            if (!financeByMonth.TryGetValue(month, out var finance))
            {
                finance = MonthlyMetricSheetResponse.Empty(month, MonthlyMetricSection.FINANCE);
                sheets.Add(finance);
            }

            var hasRevenue = revenueByMonth.TryGetValue(month, out var revenue);
            var hasCost = costByMonth.TryGetValue(month, out var cost);
            if (hasRevenue || hasCost)
            {
                var profitBeforeTax = revenue - cost;
                finance.Values[Code] = profitBeforeTax > 0m
                    ? Math.Round(profitBeforeTax * DefaultTaxRate, 2, MidpointRounding.AwayFromZero)
                    : 0m;
            }
            else
            {
                finance.Values.Remove(Code);
            }
        }

        sheets.Sort((a, b) =>
            a.PeriodStart != b.PeriodStart ? a.PeriodStart.CompareTo(b.PeriodStart) : a.Section.CompareTo(b.Section));
    }
}
