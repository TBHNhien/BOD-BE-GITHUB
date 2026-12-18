using Application.Common.Constants;
using FluentValidation;

namespace Application.Handlers.CrmOpportunities.Commands.UpdateCrmOpportunityDates;

public class UpdateCrmOpportunityDatesCommandValidator : AbstractValidator<UpdateCrmOpportunityDatesCommand>
{
    public UpdateCrmOpportunityDatesCommandValidator()
    {
        RuleFor(x => x.Id).GreaterThan(0UL);

        RuleFor(x => x)
            .Must(x => x.CreatedAtSpecified || x.ExpectedCloseDateSpecified || x.ClosedAtSpecified)
            .WithMessage(_ => MessageConstants.Crm.OpportunityDatesRequired);

        RuleFor(x => x.CreatedAt)
            .NotNull()
            .WithMessage(_ => MessageConstants.Crm.OpportunityCreatedAtRequired)
            .When(x => x.CreatedAtSpecified);

        RuleFor(x => x.CreatedAt)
            .Must(d => d!.Value.Year is >= 2000 and <= 2100)
            .WithMessage(_ => MessageConstants.Crm.DateOutOfRange)
            .When(x => x.CreatedAtSpecified && x.CreatedAt.HasValue);

        RuleFor(x => x.ExpectedCloseDate)
            .Must(d => d!.Value.Year is >= 2000 and <= 2100)
            .WithMessage(_ => MessageConstants.Crm.DateOutOfRange)
            .When(x => x.ExpectedCloseDateSpecified && x.ExpectedCloseDate.HasValue);

        RuleFor(x => x.ClosedAt)
            .Must(d => d!.Value.Year is >= 2000 and <= 2100)
            .WithMessage(_ => MessageConstants.Crm.DateOutOfRange)
            .When(x => x.ClosedAtSpecified && x.ClosedAt.HasValue);
    }
}
