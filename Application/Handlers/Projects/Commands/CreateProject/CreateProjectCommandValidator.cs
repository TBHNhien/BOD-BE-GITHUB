using Application.Handlers.Projects.DTOs;
using FluentValidation;
namespace Application.Handlers.Projects.Commands.CreateProject;

public class CreateProjectCommandValidator : AbstractValidator<CreateProjectCommand>
{
    public CreateProjectCommandValidator()
    {
        Include(new ProjectWriteRequestValidator());
        RuleFor(x => x.Code).NotEmpty().MaximumLength(100);
    }
}
