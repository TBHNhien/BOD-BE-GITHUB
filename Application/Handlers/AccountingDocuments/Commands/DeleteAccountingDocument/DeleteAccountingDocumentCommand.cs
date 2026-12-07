using Application.Common.Models;
using MediatR;

namespace Application.Handlers.AccountingDocuments.Commands.DeleteAccountingDocument;

public class DeleteAccountingDocumentCommand : IRequest<AppResponse>
{
    public ulong Id { get; set; }
}
