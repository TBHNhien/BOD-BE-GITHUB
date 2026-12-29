using Application.Common.Localization;
using FluentValidation;

namespace Application.Handlers.OrgUnits.Commands.DeleteOrgUnit;

public class DeleteOrgUnitCommandValidator : AbstractValidator<DeleteOrgUnitCommand>
{
    public DeleteOrgUnitCommandValidator()
    {
        RuleFor(x => x.Id)
            .GreaterThan(0UL).WithMessage(_ => L.Get("OrgUnit_InvalidId"));
    }
}
