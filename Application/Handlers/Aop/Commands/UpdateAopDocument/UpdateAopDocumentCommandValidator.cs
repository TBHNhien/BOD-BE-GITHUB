using Application.Common.Localization;
using Application.Handlers.Aop.DTOs;
using FluentValidation;

namespace Application.Handlers.Aop.Commands.UpdateAopDocument;

public sealed class UpdateAopDocumentCommandValidator : AbstractValidator<UpdateAopDocumentCommand>
{
    public UpdateAopDocumentCommandValidator()
    {
        RuleFor(x => x.Year)
            .InclusiveBetween(AopConstants.MinYear, AopConstants.MaxYear)
            .WithMessage(_ => L.Get("Aop_YearRange", AopConstants.MinYear, AopConstants.MaxYear));

        RuleFor(x => x.DocumentId)
            .GreaterThan(0UL)
            .WithMessage(_ => L.Get("Aop_InvalidDocumentId"));

        RuleFor(x => x.Month)
            .InclusiveBetween(1, 12)
            .When(x => x.Month.HasValue)
            .WithMessage(_ => L.Get("Aop_MonthRange"));

        RuleFor(x => x.Group)
            .Must(g => AopConstants.TryParseGroup(g, out _))
            .When(x => !string.IsNullOrWhiteSpace(x.Group))
            .WithMessage(_ => L.Get("Aop_InvalidDocumentGroup"));

        RuleFor(x => x.DisplayName)
            .NotEmpty()
            .MaximumLength(255)
            .Must(x => !x!.Contains('\0'))
            .When(x => x.DisplayName != null)
            .WithMessage(_ => L.Get("Aop_InvalidDisplayNameNotEmpty"));

        RuleFor(x => x.FileId)
            .GreaterThan(0UL)
            .When(x => x.FileId.HasValue)
            .WithMessage(_ => L.Get("Aop_InvalidFileId"));
    }
}
