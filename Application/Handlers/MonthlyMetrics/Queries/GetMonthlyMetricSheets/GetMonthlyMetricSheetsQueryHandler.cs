using Application.Common.Models;
using Application.Handlers.MonthlyMetrics.DTOs;
using Application.Interfaces.Repositories.Business;
using MediatR;

namespace Application.Handlers.MonthlyMetrics.Queries.GetMonthlyMetricSheets;

public class GetMonthlyMetricSheetsQueryHandler(IMonthlyMetricSheetRepository repository)
    : IRequestHandler<GetMonthlyMetricSheetsQuery, AppResponse<List<MonthlyMetricSheetResponse>>>
{
    public async Task<AppResponse<List<MonthlyMetricSheetResponse>>> Handle(
        GetMonthlyMetricSheetsQuery request, CancellationToken cancellationToken)
    {
        var sheets = await repository.GetRangeAsync(request.From, request.To, request.Section, cancellationToken);
        return AppResponse<List<MonthlyMetricSheetResponse>>.Success(
            sheets.Select(MonthlyMetricSheetResponse.From).ToList());
    }
}
