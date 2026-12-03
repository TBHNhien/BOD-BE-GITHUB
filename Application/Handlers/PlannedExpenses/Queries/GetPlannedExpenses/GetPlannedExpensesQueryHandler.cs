using Application.Common.Models;
using Application.Handlers.PlannedExpenses.DTOs;
using Application.Interfaces.Repositories.Business;
using MediatR;

namespace Application.Handlers.PlannedExpenses.Queries.GetPlannedExpenses;

public class GetPlannedExpensesQueryHandler(IPlannedExpenseRepository repository)
    : IRequestHandler<GetPlannedExpensesQuery, AppResponse<List<PlannedExpenseResponse>>>
{
    public async Task<AppResponse<List<PlannedExpenseResponse>>> Handle(
        GetPlannedExpensesQuery request, CancellationToken cancellationToken)
    {
        var expenses = await repository.GetListForReportingAsync(
            x => (!request.From.HasValue || x.DueDate >= request.From.Value) &&
                 (!request.To.HasValue || x.DueDate <= request.To.Value) &&
                 (!request.Status.HasValue || x.ApprovalStatus == request.Status.Value) &&
                 (!request.CategoryId.HasValue || x.CategoryId == request.CategoryId.Value),
            cancellationToken);
        return AppResponse<List<PlannedExpenseResponse>>.Success(expenses);
    }
}
