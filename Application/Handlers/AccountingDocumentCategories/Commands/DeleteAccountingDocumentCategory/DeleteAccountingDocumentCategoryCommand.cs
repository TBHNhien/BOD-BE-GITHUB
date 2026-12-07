using Application.Common.Models;
using MediatR;

namespace Application.Handlers.AccountingDocumentCategories.Commands.DeleteAccountingDocumentCategory;

public class DeleteAccountingDocumentCategoryCommand : IRequest<AppResponse>
{
    public ulong Id { get; set; }
}
