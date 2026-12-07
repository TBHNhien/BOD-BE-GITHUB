using Application.Handlers.SaasCategories.DTOs;
using FluentValidation;

namespace Application.Handlers.SaasCategories.Commands.UpdateSaasCategory;

public class UpdateSaasCategoryCommandValidator : AbstractValidator<UpdateSaasCategoryCommand>
{
    public UpdateSaasCategoryCommandValidator()
    {
        RuleFor(x => x.Id).InclusiveBetween(1UL, (ulong)long.MaxValue);
        Include(new SaasCategoryWriteRequestValidator());
    }
}
