using Application.Handlers.Projects.DTOs;
using Application.Common.Constants;
using FluentValidation;

namespace Application.Handlers.Projects.Commands.CreateProject;

public class CreateProjectCommandValidator : AbstractValidator<CreateProjectCommand>
{
    public CreateProjectCommandValidator()
    {
        Include(new ProjectWriteRequestValidator());
        RuleFor(x => x.CustomerPartnerId).NotNull().WithMessage(_ => MessageConstants.Project.CustomerRequired);
        RuleFor(x => x.Configuration).NotNull();
        RuleFor(x => x.AdditionalFields)
            .Must(fields => fields?.Keys.Contains("initialFinance", StringComparer.OrdinalIgnoreCase) != true)
            .OverridePropertyName("initialFinance")
            .WithMessage(_ => MessageConstants.Project.InitialFinanceRetired);
    }
}
