using Application.Common.Models;
using Application.Handlers.Documents.DTOs;
using MediatR;

namespace Application.Handlers.Documents.Queries.DownloadDocumentFile;

public record DownloadDocumentFileQuery(ulong Id) : IRequest<AppResponse<DocumentFileDownloadResult>>;
