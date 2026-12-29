using Application.Common.Localization;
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
            .NotNull().WithMessage(_ => L.Get("AccountingDocument_FileRequired"))
            .Must(AccountingDocumentFileValidation.HasSupportedExtension).WithMessage(_ => L.Get("AccountingDocument_SupportedExtensions"))
            .Must(AccountingDocumentFileValidation.HasValidSize).WithMessage(_ => L.Get("AccountingDocument_InvalidFileSize"))
            .Must(AccountingDocumentFileValidation.HasValidContent).WithMessage(_ => L.Get("AccountingDocument_InvalidFileContent"));
    }
}
