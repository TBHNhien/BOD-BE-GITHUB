using Application.Handlers.Aop.DTOs;
using FluentValidation;

namespace Application.Handlers.Aop.Commands.CreateAopDocument;

public sealed class CreateAopDocumentCommandValidator : AbstractValidator<CreateAopDocumentCommand>
{
    public CreateAopDocumentCommandValidator()
    {
        RuleFor(x => x.Year)
            .InclusiveBetween(AopConstants.MinYear, AopConstants.MaxYear)
            .WithMessage($"Năm kế hoạch phải nằm trong khoảng {AopConstants.MinYear}–{AopConstants.MaxYear}.");

        RuleFor(x => x.Month)
            .InclusiveBetween(1, 12)
            .WithMessage("Tháng phải nằm trong khoảng 1–12.");

        RuleFor(x => x.FileId)
            .GreaterThan(0UL)
            .WithMessage("Mã file không hợp lệ.");

        RuleFor(x => x.Group)
            .NotEmpty()
            .Must(g => AopConstants.TryParseGroup(g, out _))
            .WithMessage("Nhóm hồ sơ phải thuộc: plan, quotation, voucher, other.");

        RuleFor(x => x.DisplayName)
            .MaximumLength(255)
            .Must(x => x == null || !x.Contains('\0'))
            .When(x => x.DisplayName != null)
            .WithMessage("Tên hiển thị hồ sơ không hợp lệ (tối đa 255 ký tự).");
    }
}
