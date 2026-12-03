using Application.Handlers.Projects.DTOs;
using FluentValidation;

namespace Application.Handlers.Projects.Commands.ConfirmProjectContract;

public class ConfirmProjectContractCommandValidator : AbstractValidator<ConfirmProjectContractCommand>
{
    public ConfirmProjectContractCommandValidator() => Include(new ProjectContractActionValidator());
}
