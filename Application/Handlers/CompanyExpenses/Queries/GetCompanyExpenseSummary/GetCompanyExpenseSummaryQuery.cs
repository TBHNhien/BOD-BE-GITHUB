using Application.Common.Models;
using Application.Handlers.CompanyExpenses.DTOs;
using MediatR;

namespace Application.Handlers.CompanyExpenses.Queries.GetCompanyExpenseSummary;

public record GetCompanyExpenseSummaryQuery(CompanyExpenseFilter Filter)
    : IRequest<AppResponse<CompanyExpenseSummaryResponse>>;
