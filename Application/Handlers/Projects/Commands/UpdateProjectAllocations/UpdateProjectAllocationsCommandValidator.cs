using Application.Handlers.Projects.DTOs;
using FluentValidation;

namespace Application.Handlers.Projects.Commands.UpdateProjectAllocations;

public class UpdateProjectAllocationsCommandValidator : AbstractValidator<UpdateProjectAllocationsCommand>
{
    public UpdateProjectAllocationsCommandValidator() => Include(new ProjectAllocationsValidator());
}
