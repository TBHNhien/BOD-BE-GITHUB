using FluentValidation;

namespace Application.Handlers.DigitalTransformationRevenues.Commands.UpdateDigitalTransformationRevenue;

public class UpdateDigitalTransformationRevenueCommandValidator
    : AbstractValidator<UpdateDigitalTransformationRevenueCommand>
{
    private const decimal MaxRevenue = 999_999_999_999_999.99m;

    public UpdateDigitalTransformationRevenueCommandValidator()
    {
        RuleFor(x => x.Id)
            .GreaterThan(0UL).WithMessage("ID bản ghi không hợp lệ.");

        RuleFor(x => x.ProvinceId)
            .GreaterThan(0UL).WithMessage("ID tỉnh không hợp lệ.");

        RuleFor(x => x.PeriodStart)
            .Must(d => d.Day == 1)
            .WithMessage("Kỳ doanh thu (periodStart) phải là ngày mùng 1 của tháng (YYYY-MM-01).")
            .Must(d => d.Year is >= 2000 and <= 2100)
            .WithMessage("Năm của kỳ doanh thu phải nằm trong khoảng 2000 đến 2100.");

        RuleFor(x => x.Revenue)
            .GreaterThanOrEqualTo(0m).WithMessage("Doanh thu phải lớn hơn hoặc bằng 0.")
            .LessThanOrEqualTo(MaxRevenue).WithMessage("Doanh thu vượt quá giới hạn cho phép.");

        RuleFor(x => x.Notes)
            .MaximumLength(1000).WithMessage("Ghi chú tối đa 1000 ký tự.")
            .When(x => x.Notes != null);
    }
}
