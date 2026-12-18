using Application.Common.Models;
using MediatR;

namespace Application.Handlers.Products.Commands.DeleteProductDocument;

public class DeleteProductDocumentCommand : IRequest<AppResponse>
{
    public ulong ProductId { get; set; }
    public ulong DocumentId { get; set; }
}
