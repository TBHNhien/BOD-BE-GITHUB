using Domain.Entities.Business;

namespace Application.Interfaces.Repositories.Business;

public interface ICompanyExpenseRepository : IBaseRepository<CompanyExpense>
{
    Task<CompanyExpense?> GetForUpdateAsync(ulong id, CancellationToken cancellationToken);
}
