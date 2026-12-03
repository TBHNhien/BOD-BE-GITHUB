using Domain.Entities.Business;
using System.Linq.Expressions;
using Application.Handlers.CompanyExpenses.DTOs;
using Application.Interfaces.Paginate;

namespace Application.Interfaces.Repositories.Business;

public interface ICompanyExpenseRepository : IBaseRepository<CompanyExpense>
{
    Task<CompanyExpense?> GetForUpdateAsync(ulong id, CancellationToken cancellationToken);
    Task<CompanyExpenseResponse?> GetForReportingAsync(ulong id, CancellationToken cancellationToken);
    Task<IPaginate<CompanyExpenseResponse>> GetPageForReportingAsync(
        Expression<Func<CompanyExpense, bool>> predicate,
        Func<IQueryable<CompanyExpense>, IOrderedQueryable<CompanyExpense>> orderBy,
        int page, int size, CancellationToken cancellationToken);
}
