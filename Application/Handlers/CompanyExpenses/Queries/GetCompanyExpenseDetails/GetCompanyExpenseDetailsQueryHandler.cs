using System.Net;
using Application.Common.Constants;
using Application.Common.Models;
using Application.Handlers.CompanyExpenses.DTOs;
using Application.Interfaces.Repositories.Business;
using MediatR;

namespace Application.Handlers.CompanyExpenses.Queries.GetCompanyExpenseDetails;

public class GetCompanyExpenseDetailsQueryHandler(ICompanyExpenseRepository repository)
    : IRequestHandler<GetCompanyExpenseDetailsQuery, AppResponse<CompanyExpenseResponse>>
{
    public async Task<AppResponse<CompanyExpenseResponse>> Handle(
        GetCompanyExpenseDetailsQuery request, CancellationToken cancellationToken)
    {
        var expense = await repository.GetForReportingAsync(request.Id, cancellationToken);

        return expense == null
            ? AppResponse<CompanyExpenseResponse>.Fail(MessageConstants.Http.NotFound, statusCode: HttpStatusCode.NotFound)
            : AppResponse<CompanyExpenseResponse>.Success(expense);
    }
}
