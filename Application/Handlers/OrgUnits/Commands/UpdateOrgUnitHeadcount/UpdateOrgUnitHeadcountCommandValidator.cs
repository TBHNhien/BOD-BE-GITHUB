using FluentValidation;

namespace Application.Handlers.OrgUnits.Commands.UpdateOrgUnitHeadcount;

public class UpdateOrgUnitHeadcountCommandValidator : AbstractValidator<UpdateOrgUnitHeadcountCommand>
{
    public UpdateOrgUnitHeadcountCommandValidator()
    {
        RuleFor(x => x.Id)
            .GreaterThan(0UL).WithMessage("ID đơn vị không hợp lệ.");

        RuleFor(x => x.Headcount)
            .GreaterThanOrEqualTo(0).WithMessage("Số lượng nhân sự phải lớn hơn hoặc bằng 0.");
    }
}
