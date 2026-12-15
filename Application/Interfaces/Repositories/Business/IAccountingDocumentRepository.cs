using Domain.Entities.Business;
using Domain.Enums;

namespace Application.Interfaces.Repositories.Business;

public interface IAccountingDocumentRepository : IBaseRepository<AccountingDocument>
{
    // Must be called inside the unit-of-work transaction, by both child creation and deletion.
    Task<AccountingDocument?> GetForUpdateAsync(ulong id, CancellationToken cancellationToken = default);
    Task<bool> HasChildrenAsync(ulong id, CancellationToken cancellationToken = default);
    Task<HashSet<ulong>> GetIdsWithChildrenAsync(IReadOnlyCollection<ulong> ids, CancellationToken cancellationToken = default);
    Task<AccountingDocument?> GetWithDetailsAsync(ulong id, CancellationToken cancellationToken = default);
    Task<AccountingDocument?> GetForUpdateWithFileAsync(ulong id, CancellationToken cancellationToken = default);
    Task<List<AccountingDocument>> GetListWithDetailsAsync(
        int? year,
        ulong? categoryId,
        AccountingDocumentStatus? status,
        string? search,
        CancellationToken cancellationToken = default);
    Task<List<AccountingDocument>> GetListWithDetailsAsync(
        int? year,
        ulong? categoryId,
        AccountingDocumentStatus? status,
        string? search,
        bool rootOnly,
        ulong? parentDocumentId,
        CancellationToken cancellationToken = default);
}
