using Application.Handlers.Projects.DTOs;
using FluentValidation;

namespace Application.Handlers.Projects.Commands.SaveProjectAcceptance;

public class SaveProjectAcceptanceCommandValidator : AbstractValidator<SaveProjectAcceptanceCommand>
{
    public SaveProjectAcceptanceCommandValidator() => Include(new ProjectAcceptanceWriteValidator());
}
