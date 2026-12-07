using Application.Common.Models;
using Application.Handlers.AccountingDocuments.DTOs;
using Application.Interfaces.Repositories.Business;
using Application.Interfaces.Services;
using MediatR;

namespace Application.Handlers.AccountingDocuments.Queries.GetExecutiveAccountingDocuments;

public class GetExecutiveAccountingDocumentsQueryHandler(
    IAccountingDocumentRepository repository,
    IDateTimeService dateTimeService)
    : IRequestHandler<GetExecutiveAccountingDocumentsQuery, AppResponse<List<AccountingDocumentCategoryGroupResponse>>>
{
    public async Task<AppResponse<List<AccountingDocumentCategoryGroupResponse>>> Handle(
        GetExecutiveAccountingDocumentsQuery request, CancellationToken cancellationToken)
    {
        var year = request.Year ?? dateTimeService.UtcNow.Year;
        var documents = await repository.GetListWithDetailsAsync(year, null, null, null, cancellationToken);

        var groups = documents
            .GroupBy(x => new
            {
                x.CategoryId,
                Code = x.Category.Code,
                Name = x.Category.Name,
                SortOrder = x.Category.SortOrder
            })
            .OrderBy(g => g.Key.SortOrder)
            .ThenBy(g => g.Key.Name)
            .ThenBy(g => g.Key.CategoryId)
            .Select(g => new AccountingDocumentCategoryGroupResponse
            {
                CategoryId = g.Key.CategoryId,
                CategoryCode = g.Key.Code,
                CategoryName = g.Key.Name,
                SortOrder = g.Key.SortOrder,
                Documents = g.Select(AccountingDocumentResponse.From).ToList()
            })
            .ToList();

        return AppResponse<List<AccountingDocumentCategoryGroupResponse>>.Success(groups);
    }
}
