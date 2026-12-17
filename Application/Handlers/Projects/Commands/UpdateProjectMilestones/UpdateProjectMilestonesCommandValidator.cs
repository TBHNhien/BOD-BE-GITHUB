using Application.Common.Constants;
using Application.Handlers.Projects.DTOs;
using Domain.Enums;
using FluentValidation;

namespace Application.Handlers.Projects.Commands.UpdateProjectMilestones;

public class UpdateProjectMilestonesCommandValidator : AbstractValidator<UpdateProjectMilestonesCommand>
{
    public UpdateProjectMilestonesCommandValidator()
    {
        RuleFor(x => x.ProjectId).InclusiveBetween(1UL, (ulong)long.MaxValue);
        RuleFor(x => x.ExpectedProjectRevision).GreaterThanOrEqualTo(0);
        RuleFor(x => x.CurrentMilestone)
            .Must(type => type is null || Enum.IsDefined((ProjectMilestoneType)type.Value))
            .WithMessage(_ => MessageConstants.ProjectDossier.MilestoneTypeInvalid);

        RuleFor(x => x.Milestones).Cascade(CascadeMode.Stop).NotNull()
            .Must(items => items.All(item => item != null && Enum.IsDefined((ProjectMilestoneType)item.Type)) &&
                items.Select(item => item.Type).Distinct().Count() == items.Length)
            .WithMessage(_ => MessageConstants.ProjectDossier.MilestonesRequired)
            .DependentRules(() =>
            {
                RuleForEach(x => x.Milestones).ChildRules(item => item.RuleFor(x => x.Status)
                        .InclusiveBetween(ProjectMilestoneResponse.NotStarted, ProjectMilestoneResponse.Completed)
                        .WithMessage(_ => MessageConstants.ProjectDossier.MilestoneStatusInvalid));
            });
    }
}
