using Application.Common.Constants;
using FluentValidation;

namespace Application.Handlers.Projects.Commands.UpdateProjectSaasSubscriptions;

public class UpdateProjectSaasSubscriptionsCommandValidator : AbstractValidator<UpdateProjectSaasSubscriptionsCommand>
{
    public UpdateProjectSaasSubscriptionsCommandValidator()
    {
        RuleFor(x => x.Id).InclusiveBetween(1UL, (ulong)long.MaxValue);
        RuleFor(x => x.ExpectedProjectRevision).NotNull().GreaterThanOrEqualTo(0);
        RuleFor(x => x.SubscriptionIds).Cascade(CascadeMode.Stop).NotNull()
            .Must(ids => ids != null && ids.Distinct().Count() == ids.Length)
            .WithMessage(_ => MessageConstants.Project.DuplicateSaasSubscriptionIds);
        RuleForEach(x => x.SubscriptionIds).InclusiveBetween(1UL, (ulong)long.MaxValue);
    }
}
