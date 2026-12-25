using Application.Common.Models;
using Application.Handlers.MonthlyMetrics.DTOs;
using Application.Interfaces.Repositories.Business;
using Domain.Enums;
using MediatR;

namespace Application.Handlers.MonthlyMetrics.Queries.GetMonthlyMetricSheets;

public class GetMonthlyMetricSheetsQueryHandler(
    IMonthlyMetricSheetRepository repository,
    ICompanyExpenseRepository companyExpenseRepository,
    ICompanyExpenseCategoryRepository companyExpenseCategoryRepository)
    : IRequestHandler<GetMonthlyMetricSheetsQuery, AppResponse<List<MonthlyMetricSheetResponse>>>
{
    public async Task<AppResponse<List<MonthlyMetricSheetResponse>>> Handle(
        GetMonthlyMetricSheetsQuery request, CancellationToken cancellationToken)
    {
        var sheets = (await repository.GetRangeAsync(request.From, request.To, request.Section, cancellationToken))
            .Select(MonthlyMetricSheetResponse.From)
            .ToList();

        if (request.Section is null or MonthlyMetricSection.FINANCE)
            MonthlyTaxAmount.Apply(sheets);

        if (request.Section is null or MonthlyMetricSection.PERSONNEL_COST)
        {
            var personnelExpenseByMonth = await MonthlyPersonnelCostTotal.LoadByMonthAsync(
                companyExpenseRepository, companyExpenseCategoryRepository,
                request.From, request.To, cancellationToken);
            MonthlyPersonnelCostTotal.Apply(sheets, personnelExpenseByMonth);
        }

        return AppResponse<List<MonthlyMetricSheetResponse>>.Success(sheets);
    }
}
