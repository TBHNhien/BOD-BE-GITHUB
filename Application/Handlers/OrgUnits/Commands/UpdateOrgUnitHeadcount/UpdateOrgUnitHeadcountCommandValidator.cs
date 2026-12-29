using Application.Common.Localization;
using FluentValidation;

namespace Application.Handlers.OrgUnits.Commands.UpdateOrgUnitHeadcount;

public class UpdateOrgUnitHeadcountCommandValidator : AbstractValidator<UpdateOrgUnitHeadcountCommand>
{
    public UpdateOrgUnitHeadcountCommandValidator()
    {
        RuleFor(x => x.Id)
            .GreaterThan(0UL).WithMessage(_ => L.Get("OrgUnit_InvalidId"));

        RuleFor(x => x.Headcount)
            .GreaterThanOrEqualTo(0).WithMessage(_ => L.Get("OrgUnit_HeadcountNonNegative"));
    }
}
