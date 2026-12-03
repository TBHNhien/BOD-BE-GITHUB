using Application.Common.Constants;
using Domain.Entities.Business;
using Domain.Enums;
using FluentValidation;

namespace Application.Handlers.CompanyExpenses.DTOs;

public class CompanyExpenseWriteRequest
{
    public ExpensePeriodType PeriodType { get; set; }
    public DateOnly PeriodStart { get; set; }
    public ulong CategoryId { get; set; }
    public decimal? Amount { get; set; }
    public string? Notes { get; set => field = string.IsNullOrWhiteSpace(value) ? null : value.Trim(); }

    internal CompanyExpense ToEntity() => new()
    {
        PeriodType = PeriodType,
        PeriodStart = PeriodStart,
        CategoryId = CategoryId,
        Amount = Amount,
        Notes = Notes
    };

    internal void ApplyTo(CompanyExpense expense)
    {
        expense.PeriodType = PeriodType;
        expense.PeriodStart = PeriodStart;
        expense.CategoryId = CategoryId;
        expense.Amount = Amount;
        expense.Notes = Notes;
    }
}

internal class CompanyExpenseWriteRequestValidator : AbstractValidator<CompanyExpenseWriteRequest>
{
    public CompanyExpenseWriteRequestValidator()
    {
        RuleFor(x => x.PeriodType).IsInEnum();
        RuleFor(x => x.CategoryId).InclusiveBetween(1UL, (ulong)long.MaxValue);
        RuleFor(x => x.PeriodStart).NotEmpty()
            .Must((request, date) => date.Day == 1 &&
                (request.PeriodType != ExpensePeriodType.YEAR || date.Month == 1))
            .WithMessage("PeriodStart must be the first day of the month, or January 1 for a yearly expense.");
        RuleFor(x => x.Amount).GreaterThanOrEqualTo(0m).PrecisionScale(19, 2, true);
        RuleFor(x => x.Notes).MaximumLength(2000)
            .Must(notes => notes == null || !notes.Contains('\0'))
            .WithMessage(_ => MessageConstants.Validation.NoNullCharacters("Notes"));
    }
}
