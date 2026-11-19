using Application.Handlers.Projects.DTOs;
using FluentValidation;

namespace Application.Handlers.Projects.Commands.CreateProjectFinance;

public class CreateProjectFinanceCommandValidator : AbstractValidator<CreateProjectFinanceCommand>
{
    public CreateProjectFinanceCommandValidator()
    {
        RuleFor(x => x.Id).InclusiveBetween(1UL, (ulong)long.MaxValue);
        Include(new ProjectFinanceRequestValidator());
    }
}
