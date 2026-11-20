using Application.Common.Constants;
using FluentValidation;

namespace Application.Handlers.Partners.Queries.GetPartners;

public class GetPartnersQueryValidator : AbstractValidator<GetPartnersQuery>
{
    public GetPartnersQueryValidator()
    {
        RuleFor(x => x.ProductId).InclusiveBetween(1UL, (ulong)long.MaxValue)
            .When(x => x.ProductId.HasValue);
        RuleFor(x => x.ProjectId).InclusiveBetween(1UL, (ulong)long.MaxValue)
            .When(x => x.ProjectId.HasValue);
        RuleFor(x => x.Page).GreaterThanOrEqualTo(1)
            .Must((request, page) => (page - 1L) * request.PageSize <= int.MaxValue)
            .WithMessage("The requested page exceeds the supported pagination range.");
        RuleFor(x => x.PageSize).InclusiveBetween(1, AppConstants.MaxPageSize);
        RuleFor(x => x.Q).MaximumLength(2000)
            .Must(value => value?.Contains('\0') != true).WithMessage("Q must not contain null characters.");
        RuleFor(x => x.PartnerType).MaximumLength(50)
            .Must(value => value?.Contains('\0') != true).WithMessage("PartnerType must not contain null characters.");
        RuleFor(x => x.Status).MaximumLength(50)
            .Must(value => value?.Contains('\0') != true).WithMessage("Status must not contain null characters.");
        RuleFor(x => x.SortBy).Must(value => value is "name" or "code" or "createdat" or "updatedat")
            .WithMessage("SortBy must be name, code, createdAt or updatedAt.");
        RuleFor(x => x.SortDir).Must(value => value is "asc" or "desc")
            .WithMessage("SortDir must be asc or desc.");
    }
}
