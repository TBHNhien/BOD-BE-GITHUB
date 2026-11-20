using Application.Handlers.Industries.DTOs;
using FluentValidation;

namespace Application.Handlers.Industries.Commands.CreateIndustry;

public class CreateIndustryCommandValidator : AbstractValidator<CreateIndustryCommand>
{
    public CreateIndustryCommandValidator()
    {
        Include(new IndustryWriteRequestValidator());
    }
}
