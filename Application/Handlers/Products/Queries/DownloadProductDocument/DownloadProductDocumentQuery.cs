using Application.Common.Models;
using Application.Handlers.FileAttachments.Queries;
using MediatR;

namespace Application.Handlers.Products.Queries.DownloadProductDocument;

public class DownloadProductDocumentQuery : IRequest<AppResponse<DownloadFileResponse>>
{
    public ulong ProductId { get; set; }
    public ulong FileId { get; set; }
}
