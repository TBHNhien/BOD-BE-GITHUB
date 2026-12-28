using Application.Handlers.Aop.DTOs;
using FluentValidation;

namespace Application.Handlers.Aop.Queries.GetAopLookups;

public sealed class GetAopLookupsQueryValidator : AbstractValidator<GetAopLookupsQuery>
{
    public GetAopLookupsQueryValidator()
    {
        RuleFor(x => x.Year)
            .InclusiveBetween(AopConstants.MinYear, AopConstants.MaxYear)
            .WithMessage($"Năm kế hoạch phải nằm trong khoảng {AopConstants.MinYear}–{AopConstants.MaxYear}.");
    }
}
