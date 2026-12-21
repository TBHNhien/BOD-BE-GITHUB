using Application.Common.Models;
using Application.Interfaces.Services;
using MediatR;

namespace Application.Handlers.Documents.Commands.CancelSharePointSync;

public class CancelSharePointSyncCommandHandler(
    ISharePointDocumentSyncService syncService,
    ICurrentUserService currentUserService)
    : IRequestHandler<CancelSharePointSyncCommand, AppResponse>
{
    public Task<AppResponse> Handle(
        CancelSharePointSyncCommand request,
        CancellationToken cancellationToken) =>
        syncService.CancelRunningSyncAsync(currentUserService.UserId, cancellationToken);
}
