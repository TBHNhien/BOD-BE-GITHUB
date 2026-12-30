using Application.Interfaces.Repositories.Business;
using Application.Interfaces.Services;
using MediatR;
using Microsoft.Extensions.Logging;

namespace Application.Handlers.Documents.Commands.PurgeDeletedDocumentBlobs;

public class PurgeDeletedDocumentBlobsCommandHandler(
    ICompanyDocumentRepository companyDocumentRepository,
    IProductDocumentRepository productDocumentRepository,
    IFileService fileService,
    ILogger<PurgeDeletedDocumentBlobsCommandHandler> logger)
    : IRequestHandler<PurgeDeletedDocumentBlobsCommand, PurgeDeletedDocumentBlobsResult>
{
    public async Task<PurgeDeletedDocumentBlobsResult> Handle(
        PurgeDeletedDocumentBlobsCommand request,
        CancellationToken cancellationToken)
    {
        var batchSize = Math.Clamp(request.BatchSize, 1, 500);
        var purgedCompany = 0;
        var purgedProduct = 0;
        var failed = 0;

        var companyDocs = await companyDocumentRepository.GetSoftDeletedManualDocumentsWithFileBeforeAsync(
            request.CutoffUtc,
            batchSize,
            cancellationToken);

        foreach (var doc in companyDocs)
        {
            if (cancellationToken.IsCancellationRequested)
                break;

            if (!doc.FileAttachmentId.HasValue)
                continue;

            var fileAttachmentId = doc.FileAttachmentId.Value;
            try
            {
                var hasOtherRef = await companyDocumentRepository.HasOtherCompanyDocumentReferenceAsync(
                    fileAttachmentId,
                    doc.Id,
                    cancellationToken);

                if (!hasOtherRef && doc.FileAttachment != null)
                {
                    await fileService.DeleteFileAsync(doc.FileAttachment, cancellationToken);
                }

                await companyDocumentRepository.PurgeFileAttachmentFromSoftDeletedDocumentAsync(
                    doc.Id,
                    fileAttachmentId,
                    deleteFileAttachment: !hasOtherRef,
                    cancellationToken);

                purgedCompany++;
            }
            catch (Exception ex)
            {
                failed++;
                logger.LogWarning(
                    ex,
                    "Failed to purge blob for soft-deleted CompanyDocument {DocumentId} (FileAttachment {FileAttachmentId})",
                    doc.Id,
                    fileAttachmentId);
            }
        }

        var productDocs = await productDocumentRepository.GetSoftDeletedDocumentsWithFileBeforeAsync(
            request.CutoffUtc,
            batchSize,
            cancellationToken);

        foreach (var doc in productDocs)
        {
            if (cancellationToken.IsCancellationRequested)
                break;

            var fileAttachmentId = doc.FileAttachmentId;
            try
            {
                var hasOtherRef = await productDocumentRepository.HasOtherProductDocumentReferenceAsync(
                    fileAttachmentId,
                    doc.Id,
                    cancellationToken);

                if (!hasOtherRef && doc.File != null)
                {
                    await fileService.DeleteFileAsync(doc.File, cancellationToken);
                }

                await productDocumentRepository.PurgeSoftDeletedDocumentAsync(
                    doc.Id,
                    fileAttachmentId,
                    deleteFileAttachment: !hasOtherRef,
                    cancellationToken);

                purgedProduct++;
            }
            catch (Exception ex)
            {
                failed++;
                logger.LogWarning(
                    ex,
                    "Failed to purge blob for soft-deleted ProductDocument {DocumentId} (FileAttachment {FileAttachmentId})",
                    doc.Id,
                    fileAttachmentId);
            }
        }

        return new PurgeDeletedDocumentBlobsResult(purgedCompany, purgedProduct, failed);
    }
}
