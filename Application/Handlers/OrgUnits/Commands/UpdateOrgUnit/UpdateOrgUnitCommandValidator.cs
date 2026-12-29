using Application.Common.Localization;
using FluentValidation;

namespace Application.Handlers.OrgUnits.Commands.UpdateOrgUnit;

public class UpdateOrgUnitCommandValidator : AbstractValidator<UpdateOrgUnitCommand>
{
    public UpdateOrgUnitCommandValidator()
    {
        RuleFor(x => x.Id)
            .GreaterThan(0UL).WithMessage(_ => L.Get("OrgUnit_InvalidId"));

        RuleFor(x => x.Name)
            .NotEmpty().WithMessage(_ => L.Get("OrgUnit_NameRequired"))
            .MaximumLength(200).WithMessage(_ => L.Get("OrgUnit_NameMaxLength"));

        RuleFor(x => x.NameEn)
            .MaximumLength(200).WithMessage(_ => L.Get("OrgUnit_NameEnMaxLength"))
            .When(x => x.NameEn != null);

        RuleFor(x => x.ParentId)
            .GreaterThan(0UL).WithMessage(_ => L.Get("OrgUnit_InvalidParentId"))
            .NotEqual(x => x.Id).WithMessage(_ => L.Get("OrgUnit_CannotBeOwnParent"))
            .When(x => x.ParentId.HasValue);

        RuleFor(x => x.Headcount)
            .GreaterThanOrEqualTo(0).WithMessage(_ => L.Get("OrgUnit_HeadcountNonNegative"));

        RuleFor(x => x.DisplayOrder)
            .GreaterThanOrEqualTo(0).WithMessage(_ => L.Get("OrgUnit_SortOrderNonNegative"));
    }
}
