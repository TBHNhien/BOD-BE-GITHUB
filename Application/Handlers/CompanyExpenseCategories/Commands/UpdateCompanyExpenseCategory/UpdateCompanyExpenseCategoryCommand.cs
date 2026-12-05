using System.Text.Json.Serialization;
using Application.Common.Models;
using Application.Handlers.CompanyExpenseCategories.DTOs;
using MediatR;

namespace Application.Handlers.CompanyExpenseCategories.Commands.UpdateCompanyExpenseCategory;

public class UpdateCompanyExpenseCategoryCommand : CompanyExpenseCategoryWriteRequest, IRequest<AppResponse>
{
    [JsonIgnore]
    public ulong Id { get; set; }
}
