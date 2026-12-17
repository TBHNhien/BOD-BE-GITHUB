using Application.Common.Constants;
using Application.Interfaces.Services;
using Domain.Enums;
using FluentValidation;

namespace Application.Handlers.Projects.Commands.UpdateProjectMilestones;

public class UpdateProjectMilestonesCommandValidator : AbstractValidator<UpdateProjectMilestonesCommand>
{
    public UpdateProjectMilestonesCommandValidator(IDateTimeService clock)
    {
        RuleFor(x => x.ProjectId).InclusiveBetween(1UL, (ulong)long.MaxValue);
        RuleFor(x => x.ExpectedProjectRevision).GreaterThanOrEqualTo(0);
        RuleFor(x => x.CurrentMilestone)
            .Must(type => type is null || Enum.IsDefined((ProjectMilestoneType)type.Value))
            .WithMessage(_ => MessageConstants.ProjectDossier.MilestoneTypeInvalid);

        RuleFor(x => x.Milestones).Cascade(CascadeMode.Stop).NotNull()
            .Must(items => items.Length == Enum.GetValues<ProjectMilestoneType>().Length &&
                items.All(item => item != null && Enum.IsDefined((ProjectMilestoneType)item.Type)) &&
                items.Select(item => item.Type).Distinct().Count() == items.Length)
            .WithMessage(_ => MessageConstants.ProjectDossier.MilestonesRequired)
            .DependentRules(() =>
            {
                RuleForEach(x => x.Milestones).ChildRules(item => item.RuleFor(x => x.ActualDate)
                    .Must(date => date == null || date <= DateOnly.FromDateTime(clock.SeaNow))
                    .WithMessage(_ => MessageConstants.ProjectDossier.MilestoneActualDateInFuture));
                RuleFor(x => x.CurrentMilestone)
                    .Must((request, type) => !request.Milestones.Any(item => item.Type == type && item.ActualDate.HasValue))
                    .WithMessage(_ => MessageConstants.ProjectDossier.CurrentMilestoneCompleted);
            });
    }
}
