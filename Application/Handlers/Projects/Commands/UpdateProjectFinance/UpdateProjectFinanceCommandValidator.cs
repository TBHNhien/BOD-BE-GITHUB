using Application.Handlers.Projects.DTOs;
using FluentValidation;

namespace Application.Handlers.Projects.Commands.UpdateProjectFinance;

public class UpdateProjectFinanceCommandValidator : AbstractValidator<UpdateProjectFinanceCommand>
{
    public UpdateProjectFinanceCommandValidator() => Include(new ProjectFinanceUpdateValidator());
}
