using Application.Handlers.MonthlyMetrics.DTOs;
using Domain.Enums;

namespace Application.Handlers.MonthlyMetrics;

/// <summary>
/// Tax (<see cref="Code"/>) is never typed in directly. Users enter monthly taxable profit (<see cref="TaxableProfitCode"/>,
/// which may be negative for a loss month or positive for a profit month). For a single month, tax is
/// <c>max(0, taxableProfit * 20%)</c>. For a multi-month period (quarter/year), the period tax is computed on the
/// summed <see cref="TaxableProfitCode"/> across all months in the period (<see cref="Compute"/>).
/// </summary>
public static class MonthlyTaxAmount
{
    public const string TaxableProfitCode = "taxableProfit";
    public const string Code = "taxAmount";
    public const decimal DefaultTaxRate = 0.2m;

    public static decimal Compute(decimal taxableProfit) =>
        taxableProfit > 0m
            ? Math.Round(taxableProfit * DefaultTaxRate, 2, MidpointRounding.AwayFromZero)
            : 0m;

    public static void ApplyToValues(Dictionary<string, decimal> values)
    {
        if (values.TryGetValue(TaxableProfitCode, out var taxableProfit))
            values[Code] = Compute(taxableProfit);
        else
            values.Remove(Code);
    }

    /// <summary>
    /// Computes <see cref="Code"/> from <see cref="TaxableProfitCode"/> on every FINANCE sheet,
    /// clearing any legacy manually-entered <see cref="Code"/> left in the database.
    /// </summary>
    public static void Apply(List<MonthlyMetricSheetResponse> sheets)
    {
        foreach (var sheet in sheets)
        {
            if (sheet.Section != MonthlyMetricSection.FINANCE)
                continue;

            ApplyToValues(sheet.Values);
        }
    }
}
