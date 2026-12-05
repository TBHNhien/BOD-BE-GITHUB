using FluentValidation;

namespace Application.Handlers.OrgUnits.Commands.UpdateOrgUnit;

public class UpdateOrgUnitCommandValidator : AbstractValidator<UpdateOrgUnitCommand>
{
    public UpdateOrgUnitCommandValidator()
    {
        RuleFor(x => x.Id)
            .GreaterThan(0UL).WithMessage("ID đơn vị không hợp lệ.");

        RuleFor(x => x.Name)
            .NotEmpty().WithMessage("Tên đơn vị không được để trống.")
            .MaximumLength(200).WithMessage("Tên đơn vị tối đa 200 ký tự.");

        RuleFor(x => x.NameEn)
            .MaximumLength(200).WithMessage("Tên tiếng Anh tối đa 200 ký tự.")
            .When(x => x.NameEn != null);

        RuleFor(x => x.ParentId)
            .GreaterThan(0UL).WithMessage("Mã đơn vị cha không hợp lệ.")
            .NotEqual(x => x.Id).WithMessage("Đơn vị không thể tự làm đơn vị cha của chính mình.")
            .When(x => x.ParentId.HasValue);

        RuleFor(x => x.Headcount)
            .GreaterThanOrEqualTo(0).WithMessage("Số lượng nhân sự phải lớn hơn hoặc bằng 0.");

        RuleFor(x => x.DisplayOrder)
            .GreaterThanOrEqualTo(0).WithMessage("Thứ tự hiển thị phải lớn hơn hoặc bằng 0.");
    }
}
