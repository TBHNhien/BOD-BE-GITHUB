using Application.Interfaces.Paginate;
using Domain.Entities.Business;

namespace Application.Interfaces.Repositories.Business;

public interface IDocumentSyncLogRepository : IBaseRepository<DocumentSyncLog>
{
    Task<bool> HasRunningSyncAsync(CancellationToken cancellationToken = default);
    Task<IPaginate<DocumentSyncLog>> GetPagedLogsAsync(int page, int pageSize, CancellationToken cancellationToken = default);
}
