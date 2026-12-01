using Application.Handlers.Hr.DTOs;

namespace Application.Interfaces.Services;

public interface IHrSyncService
{
    Task<HrSyncResultDto> SyncAsync(
        bool forceFullSync,
        string triggerSource,
        ulong? triggeredByUserId,
        CancellationToken cancellationToken = default);
}
