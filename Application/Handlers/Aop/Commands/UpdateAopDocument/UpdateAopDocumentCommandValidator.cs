using Application.Handlers.Aop.DTOs;
using FluentValidation;

namespace Application.Handlers.Aop.Commands.UpdateAopDocument;

public sealed class UpdateAopDocumentCommandValidator : AbstractValidator<UpdateAopDocumentCommand>
{
    public UpdateAopDocumentCommandValidator()
    {
        RuleFor(x => x.Year)
            .InclusiveBetween(AopConstants.MinYear, AopConstants.MaxYear)
            .WithMessage($"Năm kế hoạch phải nằm trong khoảng {AopConstants.MinYear}–{AopConstants.MaxYear}.");

        RuleFor(x => x.DocumentId)
            .GreaterThan(0UL)
            .WithMessage("Mã hồ sơ không hợp lệ.");

        RuleFor(x => x.Month)
            .InclusiveBetween(1, 12)
            .When(x => x.Month.HasValue)
            .WithMessage("Tháng phải nằm trong khoảng 1–12.");

        RuleFor(x => x.Group)
            .Must(g => AopConstants.TryParseGroup(g, out _))
            .When(x => !string.IsNullOrWhiteSpace(x.Group))
            .WithMessage("Nhóm hồ sơ phải thuộc: plan, quotation, voucher, other.");

        RuleFor(x => x.DisplayName)
            .NotEmpty()
            .MaximumLength(255)
            .Must(x => !x!.Contains('\0'))
            .When(x => x.DisplayName != null)
            .WithMessage("Tên hiển thị hồ sơ không hợp lệ (không được rỗng, tối đa 255 ký tự).");

        RuleFor(x => x.FileId)
            .GreaterThan(0UL)
            .When(x => x.FileId.HasValue)
            .WithMessage("Mã file không hợp lệ.");
    }
}
