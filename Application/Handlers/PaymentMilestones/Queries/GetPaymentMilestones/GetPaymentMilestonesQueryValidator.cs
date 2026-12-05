using FluentValidation;

namespace Application.Handlers.PaymentMilestones.Queries.GetPaymentMilestones;

public class GetPaymentMilestonesQueryValidator : AbstractValidator<GetPaymentMilestonesQuery>
{
    public GetPaymentMilestonesQueryValidator()
    {
        RuleFor(x => x.To)
            .Must((query, to) => !to.HasValue || !query.From.HasValue || to.Value >= query.From.Value)
            .WithMessage("To must be on or after From.");
        RuleFor(x => x.Status).IsInEnum();
        RuleFor(x => x.ProjectId).InclusiveBetween(1UL, (ulong)long.MaxValue);
    }
}
