using Application.Common.Models;
using Application.Handlers.AccountingDocuments.DTOs;
using Application.Interfaces.Repositories.Business;
using MediatR;

namespace Application.Handlers.AccountingDocuments.Queries.GetAccountingDocuments;

public class GetAccountingDocumentsQueryHandler(IAccountingDocumentRepository repository)
    : IRequestHandler<GetAccountingDocumentsQuery, AppResponse<List<AccountingDocumentResponse>>>
{
    public async Task<AppResponse<List<AccountingDocumentResponse>>> Handle(
        GetAccountingDocumentsQuery request, CancellationToken cancellationToken)
    {
        var documents = await repository.GetListWithDetailsAsync(
            request.Year, request.CategoryId, request.Status, request.Search, cancellationToken);

        var items = documents.Select(AccountingDocumentResponse.From).ToList();
        return AppResponse<List<AccountingDocumentResponse>>.Success(items);
    }
}
