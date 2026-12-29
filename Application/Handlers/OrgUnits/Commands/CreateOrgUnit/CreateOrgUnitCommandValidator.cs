using Application.Common.Localization;
using FluentValidation;

namespace Application.Handlers.OrgUnits.Commands.CreateOrgUnit;

public class CreateOrgUnitCommandValidator : AbstractValidator<CreateOrgUnitCommand>
{
    public CreateOrgUnitCommandValidator()
    {
        RuleFor(x => x.Code)
            .MaximumLength(50).WithMessage(_ => L.Get("OrgUnit_CodeMaxLength"))
            .Matches(@"^\S+$").WithMessage(_ => L.Get("OrgUnit_CodeNoWhitespace"))
            .When(x => !string.IsNullOrWhiteSpace(x.Code));

        RuleFor(x => x.Name)
            .NotEmpty().WithMessage(_ => L.Get("OrgUnit_NameRequired"))
            .MaximumLength(200).WithMessage(_ => L.Get("OrgUnit_NameMaxLength"));

        RuleFor(x => x.NameEn)
            .MaximumLength(200).WithMessage(_ => L.Get("OrgUnit_NameEnMaxLength"))
            .When(x => x.NameEn != null);

        RuleFor(x => x.ParentId)
            .GreaterThan(0UL).WithMessage(_ => L.Get("OrgUnit_InvalidParentId"))
            .When(x => x.ParentId.HasValue);

        RuleFor(x => x.Headcount)
            .GreaterThanOrEqualTo(0).WithMessage(_ => L.Get("OrgUnit_HeadcountNonNegative"));

        RuleFor(x => x.DisplayOrder)
            .GreaterThanOrEqualTo(0).WithMessage(_ => L.Get("OrgUnit_SortOrderNonNegative"));
    }
}
