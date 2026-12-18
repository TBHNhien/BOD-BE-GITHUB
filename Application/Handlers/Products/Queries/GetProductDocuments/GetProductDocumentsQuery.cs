using Application.Common.Models;
using Application.Handlers.Products.DTOs;
using Domain.Entities.Business;
using MediatR;

namespace Application.Handlers.Products.Queries.GetProductDocuments;

public class GetProductDocumentsQuery : IRequest<AppResponse<List<ProductDocumentResponse>>>
{
    public ulong ProductId { get; set; }
    public ProductDocumentType? Type { get; set; }
}
