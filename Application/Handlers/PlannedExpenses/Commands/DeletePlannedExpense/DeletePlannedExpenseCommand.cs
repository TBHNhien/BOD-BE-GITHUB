using Application.Common.Models;
using MediatR;

namespace Application.Handlers.PlannedExpenses.Commands.DeletePlannedExpense;

public class DeletePlannedExpenseCommand : IRequest<AppResponse>
{
    public ulong Id { get; set; }
}
