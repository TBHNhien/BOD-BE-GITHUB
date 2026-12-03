using System.Text.Json.Serialization;
using Application.Common.Models;
using Application.Handlers.PlannedExpenses.DTOs;
using MediatR;

namespace Application.Handlers.PlannedExpenses.Commands.UpdatePlannedExpense;

public class UpdatePlannedExpenseCommand : PlannedExpenseWriteRequest, IRequest<AppResponse<PlannedExpenseResponse>>
{
    [JsonIgnore]
    public ulong Id { get; set; }
}
