using FluentValidation;

namespace Application.Handlers.AccountingDocuments.Commands.DeleteAccountingDocument;

public class DeleteAccountingDocumentCommandValidator : AbstractValidator<DeleteAccountingDocumentCommand>
{
    public DeleteAccountingDocumentCommandValidator()
    {
        RuleFor(x => x.Id).GreaterThan(0UL).LessThanOrEqualTo((ulong)long.MaxValue);
    }
}
