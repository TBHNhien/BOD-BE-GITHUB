using FluentValidation;

namespace Application.Handlers.SaasCategories.Commands.DeleteSaasCategory;

public class DeleteSaasCategoryCommandValidator : AbstractValidator<DeleteSaasCategoryCommand>
{
    public DeleteSaasCategoryCommandValidator()
    {
        RuleFor(x => x.Id).InclusiveBetween(1UL, (ulong)long.MaxValue);
    }
}
