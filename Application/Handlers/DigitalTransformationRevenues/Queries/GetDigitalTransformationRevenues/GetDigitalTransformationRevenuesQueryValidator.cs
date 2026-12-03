using FluentValidation;

namespace Application.Handlers.DigitalTransformationRevenues.Queries.GetDigitalTransformationRevenues;

public class GetDigitalTransformationRevenuesQueryValidator
    : AbstractValidator<GetDigitalTransformationRevenuesQuery>
{
    public GetDigitalTransformationRevenuesQueryValidator()
    {
        RuleFor(x => x.ProvinceId)
            .GreaterThan(0UL).WithMessage("ID tỉnh không hợp lệ.")
            .When(x => x.ProvinceId.HasValue);

        RuleFor(x => x)
            .Must(x => !((x.From.HasValue || x.To.HasValue) && (x.Year.HasValue || x.Quarter.HasValue)))
            .WithMessage("Không thể lọc đồng thời from/to cùng với year/quarter.");

        RuleFor(x => x.From)
            .Must(d => d!.Value.Day == 1)
            .WithMessage("Ngày bắt đầu (from) phải là ngày mùng 1 của tháng (YYYY-MM-01).")
            .When(x => x.From.HasValue);

        RuleFor(x => x.To)
            .Must(d => d!.Value.Day == 1)
            .WithMessage("Ngày kết thúc (to) phải là ngày mùng 1 của tháng (YYYY-MM-01).")
            .When(x => x.To.HasValue);

        RuleFor(x => x)
            .Must(x => x.From!.Value <= x.To!.Value)
            .WithMessage("Ngày bắt đầu (from) không được lớn hơn ngày kết thúc (to).")
            .When(x => x.From.HasValue && x.To.HasValue);

        RuleFor(x => x.Year)
            .InclusiveBetween(2000, 2100).WithMessage("Năm phải nằm trong khoảng 2000 đến 2100.")
            .When(x => x.Year.HasValue);

        RuleFor(x => x.Quarter)
            .InclusiveBetween(1, 4).WithMessage("Quý phải nằm trong khoảng 1 đến 4.")
            .When(x => x.Quarter.HasValue);

        RuleFor(x => x.Year)
            .NotNull().WithMessage("Khi lọc theo quý (quarter) bắt buộc phải truyền năm (year).")
            .When(x => x.Quarter.HasValue);
    }
}
