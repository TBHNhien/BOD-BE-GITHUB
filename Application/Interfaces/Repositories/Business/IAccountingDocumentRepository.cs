using Domain.Entities.Business;
using Domain.Enums;

namespace Application.Interfaces.Repositories.Business;

public interface IAccountingDocumentRepository : IBaseRepository<AccountingDocument>
{
    Task<AccountingDocument?> GetWithDetailsAsync(ulong id, CancellationToken cancellationToken = default);
    Task<AccountingDocument?> GetForUpdateWithFileAsync(ulong id, CancellationToken cancellationToken = default);
    Task<List<AccountingDocument>> GetListWithDetailsAsync(
        int? year,
        ulong? categoryId,
        AccountingDocumentStatus? status,
        string? search,
        CancellationToken cancellationToken = default);
}
