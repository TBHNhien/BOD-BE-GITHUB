using Application.Handlers.AccountingDocuments.DTOs;
using Application.Interfaces.Repositories.Business;
using Application.Interfaces.Services;
using Domain.Enums;
using MediatR;

namespace Application.Handlers.AccountingDocuments.Queries.DownloadAccountingDocumentFile;

public class DownloadAccountingDocumentFileQueryHandler(
    IAccountingDocumentRepository repository,
    IFileService fileService)
    : IRequestHandler<DownloadAccountingDocumentFileQuery, AccountingDocumentFileResult?>
{
    public async Task<AccountingDocumentFileResult?> Handle(
        DownloadAccountingDocumentFileQuery request, CancellationToken cancellationToken)
    {
        var document = await repository.GetWithDetailsAsync(request.Id, cancellationToken);
        if (document?.FileAttachment == null
            || document.FileAttachment.AccessScope != FileAccessScope.ACCOUNTING_PRIVATE)
            return null;

        var stream = await fileService.GetFileStreamAsync(document.FileAttachment, cancellationToken);
        if (ReferenceEquals(stream, Stream.Null))
            return null;

        return new AccountingDocumentFileResult
        {
            Stream = stream,
            FileName = document.FileAttachment.FileName,
            ContentType = string.IsNullOrWhiteSpace(document.FileAttachment.ContentType)
                ? "application/pdf"
                : document.FileAttachment.ContentType,
            Size = document.FileAttachment.Size
        };
    }
}
