using Application.Common.Models;
using Application.Handlers.PlannedExpenses.DTOs;
using MediatR;

namespace Application.Handlers.PlannedExpenses.Commands.DecidePlannedExpense;

/// <summary>Records the approval decision of a planned expense. A later decision replaces the earlier one.</summary>
public class DecidePlannedExpenseCommand : IRequest<AppResponse<PlannedExpenseResponse>>
{
    public ulong Id { get; set; }
    public bool Approved { get; set; }
}
