using FluentValidation;

namespace Application.Handlers.Products.Commands.DeleteProductAiUsage;

public class DeleteProductAiUsageCommandValidator : AbstractValidator<DeleteProductAiUsageCommand>
{
    public DeleteProductAiUsageCommandValidator()
    {
        RuleFor(x => x.ProductId).InclusiveBetween(1UL, (ulong)long.MaxValue);
        RuleFor(x => x.UsageId).InclusiveBetween(1UL, (ulong)long.MaxValue);
    }
}
