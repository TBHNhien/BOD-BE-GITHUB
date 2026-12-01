using Application.Common.Models;
using Application.Handlers.CompanyExpenses.DTOs;
using MediatR;

namespace Application.Handlers.CompanyExpenses.Commands.CreateCompanyExpense;

public class CreateCompanyExpenseCommand : CompanyExpenseWriteRequest, IRequest<AppResponse<CompanyExpenseResponse>>;
