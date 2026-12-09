using Application.Handlers.AccountingDocuments.DTOs;
using FluentValidation;

namespace Application.Handlers.AccountingDocuments.Commands.UpdateAccountingDocument;

public class UpdateAccountingDocumentCommandValidator : AbstractValidator<UpdateAccountingDocumentCommand>
{
    public UpdateAccountingDocumentCommandValidator()
    {
        RuleFor(x => x.Id).GreaterThan(0UL);
        RuleFor(x => x.CategoryId).GreaterThan(0UL);
        RuleFor(x => x.Year).InclusiveBetween(2000, 2100);
        RuleFor(x => x.Title).NotEmpty().MaximumLength(250).Must(x => !string.IsNullOrWhiteSpace(x));
        RuleFor(x => x.PeriodLabel).MaximumLength(100);
        RuleFor(x => x.Status).IsInEnum();
        When(x => x.File != null, () =>
        {
            RuleFor(x => x.File).Cascade(CascadeMode.Stop)
                .Must(AccountingDocumentFileValidation.HasSupportedExtension).WithMessage("Chỉ hỗ trợ file PDF, Word (.doc, .docx), Excel (.xls, .xlsx), PNG và JPEG (.jpg, .jpeg).")
                .Must(AccountingDocumentFileValidation.HasValidSize).WithMessage("Dung lượng file phải lớn hơn 0 và không vượt quá 20 MB.")
                .Must(AccountingDocumentFileValidation.HasValidContent).WithMessage("Nội dung file không khớp với định dạng được hỗ trợ.");
        });
    }
}
