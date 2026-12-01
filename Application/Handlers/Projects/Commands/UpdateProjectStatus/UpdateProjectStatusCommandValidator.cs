using Domain.Enums;
using FluentValidation;

namespace Application.Handlers.Projects.Commands.UpdateProjectStatus;

public class UpdateProjectStatusCommandValidator : AbstractValidator<UpdateProjectStatusCommand>
{
    public UpdateProjectStatusCommandValidator()
    {
        RuleFor(x => x.Id).InclusiveBetween(1UL, (ulong)long.MaxValue);
        RuleFor(x => x.Status).NotEmpty().IsEnumName(typeof(ProjectStatus), caseSensitive: true);
    }
}
