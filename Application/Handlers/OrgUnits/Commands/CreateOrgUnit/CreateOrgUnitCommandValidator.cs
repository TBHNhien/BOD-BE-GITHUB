using FluentValidation;

namespace Application.Handlers.OrgUnits.Commands.CreateOrgUnit;

public class CreateOrgUnitCommandValidator : AbstractValidator<CreateOrgUnitCommand>
{
    public CreateOrgUnitCommandValidator()
    {
        RuleFor(x => x.Code)
            .MaximumLength(50).WithMessage("Mã đơn vị tối đa 50 ký tự.")
            .Matches(@"^\S+$").WithMessage("Mã đơn vị không được chứa khoảng trắng.")
            .When(x => !string.IsNullOrWhiteSpace(x.Code));

        RuleFor(x => x.Name)
            .NotEmpty().WithMessage("Tên đơn vị không được để trống.")
            .MaximumLength(200).WithMessage("Tên đơn vị tối đa 200 ký tự.");

        RuleFor(x => x.NameEn)
            .MaximumLength(200).WithMessage("Tên tiếng Anh tối đa 200 ký tự.")
            .When(x => x.NameEn != null);

        RuleFor(x => x.ParentId)
            .GreaterThan(0UL).WithMessage("Mã đơn vị cha không hợp lệ.")
            .When(x => x.ParentId.HasValue);

        RuleFor(x => x.Headcount)
            .GreaterThanOrEqualTo(0).WithMessage("Số lượng nhân sự phải lớn hơn hoặc bằng 0.");

        RuleFor(x => x.DisplayOrder)
            .GreaterThanOrEqualTo(0).WithMessage("Thứ tự hiển thị phải lớn hơn hoặc bằng 0.");
    }
}
