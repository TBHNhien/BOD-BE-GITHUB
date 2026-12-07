using Application.Handlers.AccountingDocuments.DTOs;
using FluentValidation;

namespace Application.Handlers.AccountingDocuments.Commands.CreateAccountingDocument;

public class CreateAccountingDocumentCommandValidator : AbstractValidator<CreateAccountingDocumentCommand>
{
    public CreateAccountingDocumentCommandValidator()
    {
        RuleFor(x => x.CategoryId).GreaterThan(0UL);
        RuleFor(x => x.Year).InclusiveBetween(2000, 2100);
        RuleFor(x => x.Title).NotEmpty().MaximumLength(250).Must(x => !string.IsNullOrWhiteSpace(x));
        RuleFor(x => x.PeriodLabel).MaximumLength(100);
        RuleFor(x => x.Status).IsInEnum();
        RuleFor(x => x.File)
            .NotNull().WithMessage("Vui lòng chọn file PDF.")
            .Must(AccountingDocumentPdfValidation.HasPdfExtension).WithMessage("Chỉ hỗ trợ định dạng file PDF (.pdf).")
            .Must(AccountingDocumentPdfValidation.HasValidSize).WithMessage("Dung lượng file PDF phải lớn hơn 0 và không vượt quá 20 MB.")
            .Must(AccountingDocumentPdfValidation.HasPdfSignature).WithMessage("Nội dung file không đúng định dạng PDF hợp lệ.");
    }
}
