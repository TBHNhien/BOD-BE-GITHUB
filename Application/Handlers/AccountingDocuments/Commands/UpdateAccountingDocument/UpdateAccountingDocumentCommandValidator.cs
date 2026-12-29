using Application.Common.Localization;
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
                .Must(AccountingDocumentFileValidation.HasSupportedExtension).WithMessage(_ => L.Get("AccountingDocument_SupportedExtensions"))
                .Must(AccountingDocumentFileValidation.HasValidSize).WithMessage(_ => L.Get("AccountingDocument_InvalidFileSize"))
                .Must(AccountingDocumentFileValidation.HasValidContent).WithMessage(_ => L.Get("AccountingDocument_InvalidFileContent"));
        });
    }
}
