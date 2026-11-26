using FluentValidation;

namespace Application.Handlers.Products.Commands.DeleteProductAiModel;

public class DeleteProductAiModelCommandValidator : AbstractValidator<DeleteProductAiModelCommand>
{
    public DeleteProductAiModelCommandValidator()
    {
        RuleFor(x => x.ProductId).InclusiveBetween(1UL, (ulong)long.MaxValue);
        RuleFor(x => x.AiModelId).InclusiveBetween(1UL, (ulong)long.MaxValue);
    }
}
