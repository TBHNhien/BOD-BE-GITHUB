using FluentValidation;

namespace Application.Handlers.Industries.Commands.DeleteIndustry;

public class DeleteIndustryCommandValidator : AbstractValidator<DeleteIndustryCommand>
{
    public DeleteIndustryCommandValidator()
    {
        RuleFor(x => x.Id).InclusiveBetween(1UL, (ulong)long.MaxValue);
    }
}
