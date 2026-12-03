using Application.Handlers.Projects.DTOs;
using FluentValidation;

namespace Application.Handlers.Projects.Commands.SaveProjectAddendum;

public class SaveProjectAddendumCommandValidator : AbstractValidator<SaveProjectAddendumCommand>
{
    public SaveProjectAddendumCommandValidator() => Include(new ProjectAddendumWriteValidator());
}
