using Application.Common.Localization;
using Application.Handlers.Aop.DTOs;
using FluentValidation;

namespace Application.Handlers.Aop.Commands.CreateAopDocument;

public sealed class CreateAopDocumentCommandValidator : AbstractValidator<CreateAopDocumentCommand>
{
    public CreateAopDocumentCommandValidator()
    {
        RuleFor(x => x.Year)
            .InclusiveBetween(AopConstants.MinYear, AopConstants.MaxYear)
            .WithMessage(_ => L.Get("Aop_YearRange", AopConstants.MinYear, AopConstants.MaxYear));

        RuleFor(x => x.Month)
            .InclusiveBetween(1, 12)
            .WithMessage(_ => L.Get("Aop_MonthRange"));

        RuleFor(x => x.FileId)
            .GreaterThan(0UL)
            .WithMessage(_ => L.Get("Aop_InvalidFileId"));

        RuleFor(x => x.Group)
            .NotEmpty()
            .Must(g => AopConstants.TryParseGroup(g, out _))
            .WithMessage(_ => L.Get("Aop_InvalidDocumentGroup"));

        RuleFor(x => x.DisplayName)
            .MaximumLength(255)
            .Must(x => x == null || !x.Contains('\0'))
            .When(x => x.DisplayName != null)
            .WithMessage(_ => L.Get("Aop_InvalidDisplayName"));
    }
}
