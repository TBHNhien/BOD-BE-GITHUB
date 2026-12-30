using MediatR;

namespace Application.Handlers.Documents.Commands.PurgeDeletedDocumentBlobs;

public sealed record PurgeDeletedDocumentBlobsCommand(DateTime CutoffUtc, int BatchSize = 100)
    : IRequest<PurgeDeletedDocumentBlobsResult>;

public sealed record PurgeDeletedDocumentBlobsResult(
    int PurgedCompanyDocuments,
    int PurgedProductDocuments,
    int FailedCount);
