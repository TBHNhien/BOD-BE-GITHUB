using FluentValidation;

namespace Application.Handlers.PaymentMilestones.Commands.DeletePaymentMilestone;

public class DeletePaymentMilestoneCommandValidator : AbstractValidator<DeletePaymentMilestoneCommand>
{
    public DeletePaymentMilestoneCommandValidator()
    {
        RuleFor(x => x.Id).InclusiveBetween(1UL, (ulong)long.MaxValue);
    }
}
