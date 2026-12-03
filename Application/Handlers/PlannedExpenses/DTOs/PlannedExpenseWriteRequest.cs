using Application.Common.Constants;
using FluentValidation;

namespace Application.Handlers.PlannedExpenses.DTOs;

public class PlannedExpenseWriteRequest
{
    public string Title { get; set => field = value?.Trim() ?? string.Empty; } = string.Empty;
    public ulong CategoryId { get; set; }
    public DateOnly DueDate { get; set; }
    public decimal? Amount { get; set; }
    public string? Notes { get; set => field = string.IsNullOrWhiteSpace(value) ? null : value.Trim(); }
}

internal class PlannedExpenseWriteRequestValidator : AbstractValidator<PlannedExpenseWriteRequest>
{
    public PlannedExpenseWriteRequestValidator()
    {
        RuleFor(x => x.Title).NotEmpty().MaximumLength(255)
            .Must(title => !title.Contains('\0'))
            .WithMessage(_ => MessageConstants.Validation.NoNullCharacters("Title"));
        RuleFor(x => x.CategoryId).InclusiveBetween(1UL, (ulong)long.MaxValue);
        RuleFor(x => x.DueDate).Must(date => date.Year is >= 2000 and <= 2100)
            .WithMessage("DueDate year must be between 2000 and 2100.");
        RuleFor(x => x.Amount).GreaterThanOrEqualTo(0m).PrecisionScale(19, 2, true);
        RuleFor(x => x.Notes).MaximumLength(2000)
            .Must(notes => notes == null || !notes.Contains('\0'))
            .WithMessage(_ => MessageConstants.Validation.NoNullCharacters("Notes"));
    }
}
