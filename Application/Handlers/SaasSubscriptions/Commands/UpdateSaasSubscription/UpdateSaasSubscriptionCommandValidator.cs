using Application.Handlers.SaasSubscriptions.DTOs;
using FluentValidation;

namespace Application.Handlers.SaasSubscriptions.Commands.UpdateSaasSubscription;

public class UpdateSaasSubscriptionCommandValidator : AbstractValidator<UpdateSaasSubscriptionCommand>
{
    public UpdateSaasSubscriptionCommandValidator()
    {
        RuleFor(x => x.Id).InclusiveBetween(1UL, (ulong)long.MaxValue);
        Include(new SaasSubscriptionWriteRequestValidator());
    }
}
