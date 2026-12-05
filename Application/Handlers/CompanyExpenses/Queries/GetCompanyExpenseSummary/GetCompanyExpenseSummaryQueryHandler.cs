using Application.Common.Models;
using Application.Handlers.CompanyExpenses.DTOs;
using Application.Interfaces.Repositories.Business;
using Domain.Enums;
using MediatR;

namespace Application.Handlers.CompanyExpenses.Queries.GetCompanyExpenseSummary;

public class GetCompanyExpenseSummaryQueryHandler(
    ICompanyExpenseRepository repository, ICompanyExpenseCategoryRepository categoryRepository)
    : IRequestHandler<GetCompanyExpenseSummaryQuery, AppResponse<CompanyExpenseSummaryResponse>>
{
    public async Task<AppResponse<CompanyExpenseSummaryResponse>> Handle(
        GetCompanyExpenseSummaryQuery request, CancellationToken cancellationToken)
    {
        var filter = request.Filter;
        var rows = await repository.GetAllAsync(
            selector: x => new SummaryRow(x.PeriodType, x.PeriodStart, x.CategoryId, x.Amount),
            predicate: filter.GetPredicate(),
            asNoTracking: true,
            cancellationToken: cancellationToken);

        var totals = Summarize(rows);
        var byCategory = rows.ToLookup(x => x.CategoryId);
        var categories = (await categoryRepository.GetForReportingAsync(cancellationToken))
            .Where(x => (!filter.CategoryId.HasValue || x.Id == filter.CategoryId.Value) &&
                ((x.DeletedAt == null && x.IsActive) || byCategory.Contains(x.Id)));
        var breakdown = categories.Select(category =>
        {
            var categoryTotals = Summarize(byCategory[category.Id]);
            var share = totals.TotalAmount is > 0 && categoryTotals.TotalAmount is { } amount
                ? Math.Round(amount / totals.TotalAmount.Value * 100m, 2, MidpointRounding.AwayFromZero)
                : (decimal?)null;
            return new CompanyExpenseCategorySummary(category.Id, category.Code, category.Name,
                category.IsActive, category.DeletedAt != null, categoryTotals, share);
        }).ToArray();

        var monthly = rows.Where(x => x.PeriodType == ExpensePeriodType.MONTH).ToLookup(x => x.PeriodStart);
        var monthlyTrend = GetTrendMonths(filter, monthly)
            .Select(month => new CompanyExpenseTrendPoint(month, Summarize(monthly[month])))
            .ToArray();
        var yearly = rows.ToLookup(x => x.PeriodStart.Year);
        var years = filter.Year is { } year ? [year] : yearly.Select(x => x.Key).Order().ToArray();
        var yearlyTrend = years.Select(y => new CompanyExpenseTrendPoint(new DateOnly(y, 1, 1), Summarize(yearly[y])))
            .ToArray();

        return AppResponse<CompanyExpenseSummaryResponse>.Success(
            new CompanyExpenseSummaryResponse(CompanyExpenseResponse.ReportingCurrency, totals, breakdown, monthlyTrend, yearlyTrend));
    }

    private static IEnumerable<DateOnly> GetTrendMonths(
        CompanyExpenseFilter filter, ILookup<DateOnly, SummaryRow> monthly)
    {
        if (filter.PeriodType == ExpensePeriodType.YEAR)
            return [];

        if (!filter.Year.HasValue)
            return monthly.Select(x => x.Key).Order();

        var (from, to) = filter.GetDateRange();
        return Enumerable.Range(from!.Value.Month, to!.Value.Month - from.Value.Month + 1)
            .Select(month => new DateOnly(filter.Year.Value, month, 1));
    }

    private static CompanyExpenseTotals Summarize(IEnumerable<SummaryRow> rows)
    {
        decimal? monthly = null;
        decimal? annual = null;
        var entries = 0;
        var recorded = 0;

        foreach (var row in rows)
        {
            entries++;
            if (row.Amount is not { } amount)
                continue;

            recorded++;
            if (row.PeriodType == ExpensePeriodType.YEAR)
                annual = annual.GetValueOrDefault() + amount;
            else
                monthly = monthly.GetValueOrDefault() + amount;
        }

        decimal? total = recorded == 0 ? null : monthly.GetValueOrDefault() + annual.GetValueOrDefault();
        return new CompanyExpenseTotals(total, monthly, annual, entries, recorded);
    }

    private record SummaryRow(ExpensePeriodType PeriodType, DateOnly PeriodStart, ulong CategoryId, decimal? Amount);
}
