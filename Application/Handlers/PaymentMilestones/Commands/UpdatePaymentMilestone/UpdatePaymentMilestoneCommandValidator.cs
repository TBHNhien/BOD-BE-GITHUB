using Application.Handlers.PaymentMilestones.DTOs;
using FluentValidation;

namespace Application.Handlers.PaymentMilestones.Commands.UpdatePaymentMilestone;

public class UpdatePaymentMilestoneCommandValidator : AbstractValidator<UpdatePaymentMilestoneCommand>
{
    public UpdatePaymentMilestoneCommandValidator()
    {
        RuleFor(x => x.Id).InclusiveBetween(1UL, (ulong)long.MaxValue);
        Include(new PaymentMilestoneWriteRequestValidator());
    }
}
