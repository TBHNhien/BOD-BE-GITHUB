using Application.Common.Models;
using Application.Handlers.CompanyExpenseCategories.DTOs;
using MediatR;

namespace Application.Handlers.CompanyExpenseCategories.Commands.CreateCompanyExpenseCategory;

public class CreateCompanyExpenseCategoryCommand : CompanyExpenseCategoryWriteRequest, IRequest<AppResponse<CompanyExpenseCategoryResponse>>;
