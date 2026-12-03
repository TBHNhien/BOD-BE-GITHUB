using System.Text.Json.Serialization;

namespace Application.Handlers.CompanyExpenses.DTOs;

public record CompanyExpenseSummaryResponse(
    string Currency,
    CompanyExpenseTotals Totals,
    IReadOnlyList<CompanyExpenseCategorySummary> ByCategory,
    IReadOnlyList<CompanyExpenseTrendPoint> MonthlyTrend,
    IReadOnlyList<CompanyExpenseTrendPoint> YearlyTrend);

public record CompanyExpenseTotals(
    [property: JsonNumberHandling(JsonNumberHandling.WriteAsString)] decimal? TotalAmount,
    [property: JsonNumberHandling(JsonNumberHandling.WriteAsString)] decimal? MonthlyAmount,
    [property: JsonNumberHandling(JsonNumberHandling.WriteAsString)] decimal? AnnualAmount,
    int EntryCount,
    int RecordedCount)
{
    public int UnrecordedCount => EntryCount - RecordedCount;
}

public record CompanyExpenseCategorySummary(
    ulong CategoryId,
    string CategoryCode,
    string CategoryName,
    bool CategoryIsActive,
    bool CategoryIsDeleted,
    CompanyExpenseTotals Totals,
    decimal? SharePercent);

public record CompanyExpenseTrendPoint(DateOnly PeriodStart, CompanyExpenseTotals Totals);
