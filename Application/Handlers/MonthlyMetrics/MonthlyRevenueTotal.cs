using Application.Handlers.MonthlyMetrics.DTOs;
using Domain.Enums;

namespace Application.Handlers.MonthlyMetrics;

/// <summary>
/// Replaces the manual FINANCE <see cref="Code"/> figure in executive dashboard responses with the computed
/// company-wide revenue per month (accepted Project + DX phases + SaaS + manual Training/Other), matching
/// <c>GET /api/v1/dashboard/executive/overview</c>.
/// </summary>
public static class MonthlyRevenueTotal
{
    public const string Code = "revenueTotal";

    public static void Apply(List<MonthlyMetricSheetResponse> sheets, IReadOnlyDictionary<DateOnly, decimal> revenueByMonth)
    {
        var financeByMonth = sheets
            .Where(x => x.Section == MonthlyMetricSection.FINANCE)
            .ToDictionary(x => x.PeriodStart);

        foreach (var month in financeByMonth.Keys.Union(revenueByMonth.Keys).ToList())
        {
            if (!financeByMonth.TryGetValue(month, out var finance))
            {
                finance = MonthlyMetricSheetResponse.Empty(month, MonthlyMetricSection.FINANCE);
                sheets.Add(finance);
            }

            if (revenueByMonth.TryGetValue(month, out var revenue))
                finance.Values[Code] = revenue;
            else
                finance.Values.Remove(Code);
        }

        sheets.Sort((a, b) =>
            a.PeriodStart != b.PeriodStart ? a.PeriodStart.CompareTo(b.PeriodStart) : a.Section.CompareTo(b.Section));
    }
}
