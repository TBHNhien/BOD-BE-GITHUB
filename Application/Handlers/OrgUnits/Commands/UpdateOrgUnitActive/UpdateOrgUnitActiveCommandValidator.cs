using FluentValidation;

namespace Application.Handlers.OrgUnits.Commands.UpdateOrgUnitActive;

public class UpdateOrgUnitActiveCommandValidator : AbstractValidator<UpdateOrgUnitActiveCommand>
{
    public UpdateOrgUnitActiveCommandValidator()
    {
        RuleFor(x => x.Id)
            .GreaterThan(0UL).WithMessage("ID đơn vị không hợp lệ.");
    }
}
