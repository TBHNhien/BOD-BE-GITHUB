using Application.Handlers.PaymentMilestones.DTOs;
using FluentValidation;

namespace Application.Handlers.PaymentMilestones.Commands.CreatePaymentMilestone;

public class CreatePaymentMilestoneCommandValidator : AbstractValidator<CreatePaymentMilestoneCommand>
{
    public CreatePaymentMilestoneCommandValidator()
    {
        Include(new PaymentMilestoneWriteRequestValidator());
    }
}
