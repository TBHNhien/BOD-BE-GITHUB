using Application.Handlers.Projects.DTOs;
using FluentValidation;

namespace Application.Handlers.Projects.Commands.SaveProjectSow;

public class SaveProjectSowCommandValidator : AbstractValidator<SaveProjectSowCommand>
{
    public SaveProjectSowCommandValidator() => Include(new ProjectSowWriteValidator());
}
