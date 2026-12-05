using Application.Common.Models;
using MediatR;

namespace Application.Handlers.CompanyExpenses.Commands.DeleteCompanyExpense;

public class DeleteCompanyExpenseCommand : IRequest<AppResponse>
{
    public ulong Id { get; set; }
}
