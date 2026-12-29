using Application.Common.Localization;
using FluentValidation;

namespace Application.Handlers.OrgUnits.Commands.UpdateOrgUnitActive;

public class UpdateOrgUnitActiveCommandValidator : AbstractValidator<UpdateOrgUnitActiveCommand>
{
    public UpdateOrgUnitActiveCommandValidator()
    {
        RuleFor(x => x.Id)
            .GreaterThan(0UL).WithMessage(_ => L.Get("OrgUnit_InvalidId"));
    }
}
