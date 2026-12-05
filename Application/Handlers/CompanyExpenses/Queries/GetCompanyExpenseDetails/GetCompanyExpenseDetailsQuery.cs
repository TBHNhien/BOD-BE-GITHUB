using Application.Common.Models;
using Application.Handlers.CompanyExpenses.DTOs;
using MediatR;

namespace Application.Handlers.CompanyExpenses.Queries.GetCompanyExpenseDetails;

public record GetCompanyExpenseDetailsQuery(ulong Id) : IRequest<AppResponse<CompanyExpenseResponse>>;
