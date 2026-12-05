using System.Linq.Expressions;
using Application.Common.Constants;
using Application.Common.Extensions;
using Application.Common.Helpers;
using Domain.Entities.Business;
using Domain.Enums;
using FluentValidation;

namespace Application.Handlers.CompanyExpenses.DTOs;

public class CompanyExpenseFilter
{
    public int? Year { get; set; }
    public int? Quarter { get; set; }
    public int? Month { get; set; }
    public DateOnly? FromDate { get; set; }
    public DateOnly? ToDate { get; set; }
    public ExpensePeriodType? PeriodType { get; set; }
    public ulong? CategoryId { get; set; }
    public decimal? MinAmount { get; set; }
    public decimal? MaxAmount { get; set; }
    public bool? HasAmount { get; set; }
    public string? Search { get; set => field = value?.Trim(); }

    internal (DateOnly? From, DateOnly? To) GetDateRange()
    {
        if (Year is not { } year)
            return (FromDate, ToDate);

        var quarterStart = Quarter.HasValue ? (Quarter.Value - 1) * 3 + 1 : 1;
        var firstMonth = Month ?? quarterStart;
        var lastMonth = Month ?? (Quarter.HasValue ? quarterStart + 2 : 12);
        return (new DateOnly(year, firstMonth, 1), new DateOnly(year, lastMonth, DateTime.DaysInMonth(year, lastMonth)));
    }

    internal Expression<Func<CompanyExpense, bool>> GetPredicate()
    {
        var (from, to) = GetDateRange();
        // A YEAR row belongs to the complete year and is never attributed to a partial window.
        int? lastFullYear = to is { } end ? end.Year - (end is { Month: 12, Day: 31 } ? 0 : 1) : null;
        var periodType = PeriodType;
        var category = CategoryId;
        var minAmount = MinAmount;
        var maxAmount = MaxAmount;
        var hasAmount = HasAmount;
        var search = SearchNormalizer.BuildVietnameseTextSearchPredicate<CompanyExpense>(Search, x => x.Notes);

        return search.AndAlso(x =>
            (!from.HasValue || x.PeriodStart >= from.Value) &&
            (!to.HasValue || x.PeriodStart <= to.Value) &&
            (x.PeriodType != ExpensePeriodType.YEAR || !lastFullYear.HasValue ||
                x.PeriodStart.Year <= lastFullYear.Value) &&
            (!periodType.HasValue || x.PeriodType == periodType.Value) &&
            (!category.HasValue || x.CategoryId == category.Value) &&
            (!minAmount.HasValue || x.Amount >= minAmount.Value) &&
            (!maxAmount.HasValue || x.Amount <= maxAmount.Value) &&
            (!hasAmount.HasValue || x.Amount.HasValue == hasAmount.Value));
    }
}

internal class CompanyExpenseFilterValidator : AbstractValidator<CompanyExpenseFilter>
{
    public CompanyExpenseFilterValidator()
    {
        RuleFor(x => x.Year).InclusiveBetween(1, 9999)
            .Must((filter, year) => !year.HasValue || (filter.FromDate == null && filter.ToDate == null))
            .WithMessage("Use either year, quarter and month filters or a custom date range.");
        RuleFor(x => x.Quarter).InclusiveBetween(1, 4)
            .Must((filter, quarter) => !quarter.HasValue || filter.Year.HasValue)
            .WithMessage("Year is required when filtering by quarter.");
        RuleFor(x => x.Month).InclusiveBetween(1, 12)
            .Must((filter, month) => !month.HasValue || (filter.Year.HasValue && !filter.Quarter.HasValue))
            .WithMessage("Month requires a year and cannot be combined with quarter.");
        RuleFor(x => x.ToDate)
            .Must((filter, to) => !to.HasValue || !filter.FromDate.HasValue || to.Value >= filter.FromDate.Value)
            .WithMessage("ToDate must be on or after FromDate.");
        RuleFor(x => x.PeriodType).IsInEnum()
            .Must((filter, type) => type != ExpensePeriodType.YEAR ||
                (filter.Month == null && filter.Quarter == null))
            .WithMessage("Yearly expenses cannot be filtered by month or quarter.");
        RuleFor(x => x.CategoryId).InclusiveBetween(1UL, (ulong)long.MaxValue);
        RuleFor(x => x.MinAmount).GreaterThanOrEqualTo(0m).PrecisionScale(19, 2, true);
        RuleFor(x => x.MaxAmount).GreaterThanOrEqualTo(0m).PrecisionScale(19, 2, true)
            .GreaterThanOrEqualTo(x => x.MinAmount)
            .When(x => x.MinAmount.HasValue && x.MaxAmount.HasValue, ApplyConditionTo.CurrentValidator);
        RuleFor(x => x.Search).MaximumLength(2000)
            .Must(search => search == null || !search.Contains('\0'))
            .WithMessage(_ => MessageConstants.Validation.NoNullCharacters("Search"));
    }
}
