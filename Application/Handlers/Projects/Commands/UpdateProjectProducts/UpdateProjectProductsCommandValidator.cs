using Application.Handlers.Projects.DTOs;
using FluentValidation;

namespace Application.Handlers.Projects.Commands.UpdateProjectProducts;

public class UpdateProjectProductsCommandValidator : AbstractValidator<UpdateProjectProductsCommand>
{
    public UpdateProjectProductsCommandValidator()
    {
        RuleFor(x => x.Id).InclusiveBetween(1UL, (ulong)long.MaxValue);

        RuleFor(x => x.Items).Cascade(CascadeMode.Stop).NotNull()
            .Must(items => items!.OfType<ProjectProductLinkRequest>()
                .GroupBy(item => (item.ProductId, item.RelationType))
                .All(group => group.Count() == 1))
            .WithMessage("Items must not contain duplicate ProductId and RelationType pairs.");

        RuleForEach(x => x.Items).NotNull().ChildRules(item =>
        {
            item.RuleFor(x => x.ProductId).InclusiveBetween(1UL, (ulong)long.MaxValue);
            item.RuleFor(x => x.RelationType).NotEmpty().MaximumLength(50)
                .Must(type => !type.Contains('\0')).WithMessage("RelationType must not contain null characters.");
        });
    }
}
