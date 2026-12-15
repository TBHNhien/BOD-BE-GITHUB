using Application.Handlers.AccountingDocuments.DTOs;
using FluentValidation;

namespace Application.Handlers.AccountingDocuments.Commands.CreateAccountingDocument;

public class CreateAccountingDocumentCommandValidator : AbstractValidator<CreateAccountingDocumentCommand>
{
    public CreateAccountingDocumentCommandValidator()
    {
        RuleFor(x => x.ParentDocumentId).GreaterThan(0UL).LessThanOrEqualTo((ulong)long.MaxValue)
            .When(x => x.ParentDocumentId.HasValue);
        RuleFor(x => x.CategoryId).GreaterThan(0UL);
        RuleFor(x => x.Year).InclusiveBetween(2000, 2100);
        RuleFor(x => x.Title).NotEmpty().MaximumLength(250).Must(x => !string.IsNullOrWhiteSpace(x));
        RuleFor(x => x.PeriodLabel).MaximumLength(100);
        RuleFor(x => x.Status).IsInEnum();
        RuleFor(x => x.File).Cascade(CascadeMode.Stop)
            .NotNull().WithMessage("Vui lòng chọn file hồ sơ.")
            .Must(AccountingDocumentFileValidation.HasSupportedExtension).WithMessage("Chỉ hỗ trợ file PDF, Word (.doc, .docx), Excel (.xls, .xlsx), PNG và JPEG (.jpg, .jpeg).")
            .Must(AccountingDocumentFileValidation.HasValidSize).WithMessage("Dung lượng file phải lớn hơn 0 và không vượt quá 20 MB.")
            .Must(AccountingDocumentFileValidation.HasValidContent).WithMessage("Nội dung file không khớp với định dạng được hỗ trợ.");
    }
}
