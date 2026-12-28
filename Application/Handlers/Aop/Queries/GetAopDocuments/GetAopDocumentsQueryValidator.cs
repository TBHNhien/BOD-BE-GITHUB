using Application.Handlers.Aop.DTOs;
using FluentValidation;

namespace Application.Handlers.Aop.Queries.GetAopDocuments;

public sealed class GetAopDocumentsQueryValidator : AbstractValidator<GetAopDocumentsQuery>
{
    public GetAopDocumentsQueryValidator()
    {
        RuleFor(x => x.Year)
            .InclusiveBetween(AopConstants.MinYear, AopConstants.MaxYear)
            .WithMessage($"Năm kế hoạch phải nằm trong khoảng {AopConstants.MinYear}–{AopConstants.MaxYear}.");

        RuleFor(x => x.Month)
            .InclusiveBetween(1, 12)
            .When(x => x.Month.HasValue)
            .WithMessage("Tháng phải nằm trong khoảng 1–12.");
    }
}
