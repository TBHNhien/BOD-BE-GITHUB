using Application.Handlers.Projects.DTOs;
using FluentValidation;

namespace Application.Handlers.Projects.Commands.CreateProject;

public class CreateProjectCommandValidator : AbstractValidator<CreateProjectCommand>
{
    public CreateProjectCommandValidator()
    {
        Include(new ProjectWriteRequestValidator());
        RuleFor(x => x.Configuration).NotNull();
        RuleFor(x => x.InitialFinance!).SetValidator(new ProjectFinanceRequestValidator());
    }
}
