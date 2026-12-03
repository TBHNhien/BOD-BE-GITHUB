using Domain.Entities.Business;

namespace Application.Interfaces.Repositories.Business;

public interface ICompanyExpenseCategoryRepository : IBaseRepository<CompanyExpenseCategory>
{
    Task<bool> CodeExistsAsync(string code, CancellationToken cancellationToken = default);
    Task<CompanyExpenseCategory?> GetForUpdateAsync(ulong id, CancellationToken cancellationToken);
    Task<CompanyExpenseCategory?> GetForUpdateIncludingDeletedAsync(ulong id, CancellationToken cancellationToken);
    Task<List<CompanyExpenseCategory>> GetForReportingAsync(CancellationToken cancellationToken);
}
