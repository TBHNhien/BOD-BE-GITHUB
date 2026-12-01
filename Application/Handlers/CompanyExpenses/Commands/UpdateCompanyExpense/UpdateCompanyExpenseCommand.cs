using System.Text.Json.Serialization;
using Application.Common.Models;
using Application.Handlers.CompanyExpenses.DTOs;
using MediatR;

namespace Application.Handlers.CompanyExpenses.Commands.UpdateCompanyExpense;

public class UpdateCompanyExpenseCommand : CompanyExpenseWriteRequest, IRequest<AppResponse>
{
    [JsonIgnore]
    public ulong Id { get; set; }
}
