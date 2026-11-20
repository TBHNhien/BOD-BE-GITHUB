using Application.Common.Constants;
using FluentValidation;

namespace Application.Handlers.Industries.Queries.GetIndustryList;

public class GetIndustryListQueryValidator : AbstractValidator<GetIndustryListQuery>
{
    public GetIndustryListQueryValidator()
    {
        RuleFor(x => x.Page).GreaterThanOrEqualTo(1)
            .Must((request, page) => (page - 1L) * request.PageSize <= int.MaxValue)
            .WithMessage("The requested page exceeds the supported pagination range.");
        RuleFor(x => x.PageSize).InclusiveBetween(1, AppConstants.MaxPageSize);
        RuleFor(x => x.Q).MaximumLength(2000)
            .Must(value => value?.Contains('\0') != true).WithMessage("Q must not contain null characters.");
    }
}
