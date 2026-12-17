using Application.Common.Constants;
using FluentValidation;

namespace Application.Handlers.CrmOpportunities.Commands.UpdateCrmOpportunityFinancials;

public class UpdateCrmOpportunityFinancialsCommandValidator : AbstractValidator<UpdateCrmOpportunityFinancialsCommand>
{
    public UpdateCrmOpportunityFinancialsCommandValidator()
    {
        RuleFor(x => x.Id).GreaterThan(0ul);
        RuleFor(x => x.FinalValue)
            .NotNull().WithMessage("finalValue cannot be null when specified.")
            .GreaterThanOrEqualTo(0m)
            .PrecisionScale(19, 2, true)
            .When(x => x.FinalValueSpecified);
        RuleFor(x => x.Cost)
            .GreaterThanOrEqualTo(0m)
            .PrecisionScale(19, 2, true)
            .When(x => x.Cost.HasValue);
        RuleFor(x => x.CostNote)
            .MaximumLength(1000)
            .Must(n => !n!.Contains('\0'))
            .WithMessage(_ => MessageConstants.Validation.NoNullCharacters("CostNote"))
            .When(x => x.CostNote != null);
        RuleFor(x => x.ClosedAt)
            .NotNull().WithMessage("closedAt cannot be null when specified.")
            .Must(d => d!.Value.Year is >= 2000 and <= 2100)
            .When(x => x.ClosedAtSpecified);
    }
}
