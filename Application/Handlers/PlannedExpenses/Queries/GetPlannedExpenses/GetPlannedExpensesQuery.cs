using Application.Common.Models;
using Application.Handlers.PlannedExpenses.DTOs;
using Domain.Enums;
using MediatR;

namespace Application.Handlers.PlannedExpenses.Queries.GetPlannedExpenses;

/// <summary>Planned expenses due between <c>From</c> and <c>To</c> (both inclusive, both optional).</summary>
public record GetPlannedExpensesQuery(
    DateOnly? From = null,
    DateOnly? To = null,
    PlannedExpenseApprovalStatus? Status = null,
    ulong? CategoryId = null) : IRequest<AppResponse<List<PlannedExpenseResponse>>>;
