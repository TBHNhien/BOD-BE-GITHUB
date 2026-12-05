using FluentValidation;

namespace Application.Handlers.SaasSubscriptions.Commands.DeleteSaasSubscription;

public class DeleteSaasSubscriptionCommandValidator : AbstractValidator<DeleteSaasSubscriptionCommand>
{
    public DeleteSaasSubscriptionCommandValidator()
    {
        RuleFor(x => x.Id).InclusiveBetween(1UL, (ulong)long.MaxValue);
    }
}
