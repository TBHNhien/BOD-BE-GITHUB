using System.Net;
using Application.Common.Constants;
using Application.Common.Models;
using Application.Handlers.CompanyExpenseCategories.DTOs;
using Application.Interfaces.Repositories.Business;
using MediatR;

namespace Application.Handlers.CompanyExpenseCategories.Queries.GetCompanyExpenseCategoryDetails;

public class GetCompanyExpenseCategoryDetailsQueryHandler(ICompanyExpenseCategoryRepository repository)
    : IRequestHandler<GetCompanyExpenseCategoryDetailsQuery, AppResponse<CompanyExpenseCategoryResponse>>
{
    public async Task<AppResponse<CompanyExpenseCategoryResponse>> Handle(
        GetCompanyExpenseCategoryDetailsQuery request, CancellationToken cancellationToken)
    {
        var category = await repository.FirstOrDefaultAsync<CompanyExpenseCategoryResponse>(
            predicate: x => x.Id == request.Id, asNoTracking: true, cancellationToken: cancellationToken);
        return category == null
            ? AppResponse<CompanyExpenseCategoryResponse>.Fail(MessageConstants.Http.NotFound, statusCode: HttpStatusCode.NotFound)
            : AppResponse<CompanyExpenseCategoryResponse>.Success(category);
    }
}
