using Application.Common.Models;
using Application.Handlers.Documents.DTOs;
using Application.Interfaces.Services;
using MediatR;

namespace Application.Handlers.Documents.Commands.SyncSharePointDocuments;

public class SyncSharePointDocumentsCommandHandler(
    ISharePointDocumentSyncService syncService,
    ICurrentUserService currentUserService)
    : IRequestHandler<SyncSharePointDocumentsCommand, AppResponse<DocumentSyncResultDto>>
{
    public Task<AppResponse<DocumentSyncResultDto>> Handle(
        SyncSharePointDocumentsCommand request,
        CancellationToken cancellationToken) =>
        syncService.SyncAsync(request.TriggerSource, currentUserService.UserId, cancellationToken);
}
