using Application.Common.Models;
using Application.Handlers.Products.DTOs;
using MediatR;

namespace Application.Handlers.Products.Queries.GetProductDocumentDownloadUrl;

public class GetProductDocumentDownloadUrlQuery : IRequest<AppResponse<ProductDocumentDownloadUrlResponse>>
{
    public ulong ProductId { get; set; }
    public ulong FileId { get; set; }
    public bool Inline { get; set; }
}
