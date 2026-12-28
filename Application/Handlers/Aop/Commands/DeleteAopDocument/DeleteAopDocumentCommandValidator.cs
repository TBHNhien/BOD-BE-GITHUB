using Application.Handlers.Aop.DTOs;
using FluentValidation;

namespace Application.Handlers.Aop.Commands.DeleteAopDocument;

public sealed class DeleteAopDocumentCommandValidator : AbstractValidator<DeleteAopDocumentCommand>
{
    public DeleteAopDocumentCommandValidator()
    {
        RuleFor(x => x.Year)
            .InclusiveBetween(AopConstants.MinYear, AopConstants.MaxYear)
            .WithMessage($"Năm kế hoạch phải nằm trong khoảng {AopConstants.MinYear}–{AopConstants.MaxYear}.");

        RuleFor(x => x.DocumentId)
            .GreaterThan(0UL)
            .WithMessage("Mã hồ sơ không hợp lệ.");
    }
}
