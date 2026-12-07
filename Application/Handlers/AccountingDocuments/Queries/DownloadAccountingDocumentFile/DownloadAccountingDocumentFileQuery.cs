using Application.Handlers.AccountingDocuments.DTOs;
using MediatR;

namespace Application.Handlers.AccountingDocuments.Queries.DownloadAccountingDocumentFile;

public record DownloadAccountingDocumentFileQuery(ulong Id) : IRequest<AccountingDocumentFileResult?>;
