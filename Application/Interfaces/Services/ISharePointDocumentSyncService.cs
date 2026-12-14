using Application.Common.Models;
using Application.Handlers.Documents.DTOs;

namespace Application.Interfaces.Services;

public interface ISharePointDocumentSyncService
{
    Task<AppResponse<DocumentSyncResultDto>> SyncAsync(
        string triggerSource,
        ulong? triggeredByUserId,
        CancellationToken cancellationToken = default);
}
