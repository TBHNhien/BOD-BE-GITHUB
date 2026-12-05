using Application.Common.Constants;
using FluentValidation;

namespace Application.Handlers.DigitalTransformationRevenues.Commands.BatchUpsertDigitalTransformationRevenue;

public class BatchUpsertDigitalTransformationRevenueCommandValidator
    : AbstractValidator<BatchUpsertDigitalTransformationRevenueCommand>
{
    private const int MaxBatchSize = 500;
    private const decimal MaxRevenue = 999_999_999_999_999.99m;

    public BatchUpsertDigitalTransformationRevenueCommandValidator()
    {
        RuleFor(x => x.Items)
            .NotEmpty().WithMessage("Danh sách items không được để trống.")
            .Must(items => items.Count <= MaxBatchSize)
            .WithMessage($"Mỗi lần lưu hàng loạt tối đa {MaxBatchSize} dòng.")
            .Must(items => items.Select(i => (i.ProvinceId, i.PeriodStart)).Distinct().Count() == items.Count)
            .WithMessage("Danh sách chứa cặp tỉnh (provinceId) và tháng (periodStart) bị trùng lặp.");

        RuleForEach(x => x.Items).ChildRules(item =>
        {
            item.RuleFor(i => i.ProvinceId)
                .GreaterThan(0UL).WithMessage(_ => MessageConstants.Common.InvalidValue);

            item.RuleFor(i => i.PeriodStart)
                .Must(d => d.Day == 1)
                .WithMessage("Kỳ doanh thu (periodStart) phải là ngày mùng 1 của tháng (YYYY-MM-01).")
                .Must(d => d.Year is >= 2000 and <= 2100)
                .WithMessage("Năm của kỳ doanh thu phải nằm trong khoảng 2000 đến 2100.");

            item.RuleFor(i => i.Revenue)
                .GreaterThanOrEqualTo(0m).WithMessage("Doanh thu phải lớn hơn hoặc bằng 0.")
                .LessThanOrEqualTo(MaxRevenue).WithMessage("Doanh thu vượt quá giới hạn cho phép.")
                .When(i => i.Revenue.HasValue);

            item.RuleFor(i => i.Notes)
                .MaximumLength(1000).WithMessage("Ghi chú tối đa 1000 ký tự.")
                .Must(n => n == null || !n.Contains('\0'))
                .WithMessage(_ => MessageConstants.Validation.NoNullCharacters("Notes"))
                .When(i => i.Notes != null);
        });
    }
}
