using Application.Handlers.Industries.DTOs;
using FluentValidation;

namespace Application.Handlers.Industries.Commands.UpdateIndustry;

public class UpdateIndustryCommandValidator : AbstractValidator<UpdateIndustryCommand>
{
    public UpdateIndustryCommandValidator()
    {
        RuleFor(x => x.Id).InclusiveBetween(1UL, (ulong)long.MaxValue);
        Include(new IndustryWriteRequestValidator());
    }
}
