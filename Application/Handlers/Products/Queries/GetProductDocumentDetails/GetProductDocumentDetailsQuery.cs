using Application.Common.Models;
using Application.Handlers.Products.DTOs;
using MediatR;

namespace Application.Handlers.Products.Queries.GetProductDocumentDetails;

public class GetProductDocumentDetailsQuery : IRequest<AppResponse<ProductDocumentResponse>>
{
    public ulong ProductId { get; set; }
    public ulong DocumentId { get; set; }
}
