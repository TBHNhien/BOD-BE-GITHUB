using Application.Common.Models;
using Application.Handlers.PlannedExpenses.DTOs;
using MediatR;

namespace Application.Handlers.PlannedExpenses.Commands.CreatePlannedExpense;

public class CreatePlannedExpenseCommand : PlannedExpenseWriteRequest, IRequest<AppResponse<PlannedExpenseResponse>>;
