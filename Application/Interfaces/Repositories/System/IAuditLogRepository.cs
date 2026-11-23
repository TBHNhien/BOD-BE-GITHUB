using Application.Handlers.AuditLogs.DTOs;
using Application.Interfaces.Paginate;
using Domain.Entities.System;

namespace Application.Interfaces.Repositories.System;

public interface IAuditLogRepository : IBaseRepository<AuditLog>
{
    Task<IPaginate<AuditLogChangeSetResponse>> GetPagedChangeSetsAsync(
        AuditLogFilterRequest filter,
        CancellationToken cancellationToken = default);

    Task<AuditLogChangeSetDetailResponse?> GetChangeSetDetailAsync(
        Guid changeSetId,
        CancellationToken cancellationToken = default);

    Task<List<string>> GetDistinctEntityTablesAsync(
        CancellationToken cancellationToken = default);
}
