using System.Text.Json.Serialization;
using Application.Common.Models;
using MediatR;

namespace Application.Handlers.CompanyExpenseCategories.Commands.DeleteCompanyExpenseCategory;

public class DeleteCompanyExpenseCategoryCommand : IRequest<AppResponse>
{
    [JsonIgnore]
    public ulong Id { get; set; }
}
