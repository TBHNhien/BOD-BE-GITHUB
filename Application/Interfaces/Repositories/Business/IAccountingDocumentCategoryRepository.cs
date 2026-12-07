using Domain.Entities.Business;

namespace Application.Interfaces.Repositories.Business;

public interface IAccountingDocumentCategoryRepository : IBaseRepository<AccountingDocumentCategory>
{
    Task<bool> CodeExistsAsync(string code, CancellationToken cancellationToken = default);
    Task<AccountingDocumentCategory?> GetForUpdateAsync(ulong id, CancellationToken cancellationToken = default);
    Task<List<AccountingDocumentCategory>> GetAllIncludingDeletedAsync(CancellationToken cancellationToken = default);
}
