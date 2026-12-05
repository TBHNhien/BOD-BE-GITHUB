using Application.Handlers.SaasSubscriptions.DTOs;
using FluentValidation;

namespace Application.Handlers.SaasSubscriptions.Commands.CreateSaasSubscription;

public class CreateSaasSubscriptionCommandValidator : AbstractValidator<CreateSaasSubscriptionCommand>
{
    public CreateSaasSubscriptionCommandValidator()
    {
        Include(new SaasSubscriptionWriteRequestValidator());
    }
}
