using Application.Common.Models;
using Application.Handlers.AccountingDocuments.DTOs;
using Application.Interfaces.Repositories.Business;
using MediatR;

namespace Application.Handlers.AccountingDocuments.Queries.GetAccountingDocuments;

public class GetAccountingDocumentsQueryHandler(IAccountingDocumentRepository repository)
    : IRequestHandler<GetAccountingDocumentsQuery, AppResponse<List<AccountingDocumentListItemResponse>>>
{
    public async Task<AppResponse<List<AccountingDocumentListItemResponse>>> Handle(
        GetAccountingDocumentsQuery request, CancellationToken cancellationToken)
    {
        var documents = await repository.GetListWithDetailsAsync(
            request.Year, request.CategoryId, request.Status, request.Search,
            request.RootOnly, request.ParentDocumentId, cancellationToken);

        var parentIds = documents.Count == 0
            ? new HashSet<ulong>()
            : await repository.GetIdsWithChildrenAsync(documents.Select(x => x.Id).ToArray(), cancellationToken);
        var items = documents.Select(x => AccountingDocumentListItemResponse.From(x, parentIds.Contains(x.Id))).ToList();
        return AppResponse<List<AccountingDocumentListItemResponse>>.Success(items);
    }
}
