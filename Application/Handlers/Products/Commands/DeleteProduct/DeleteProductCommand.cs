using Application.Common.Models;
using MediatR;

namespace Application.Handlers.Products.Commands.DeleteProduct;

public class DeleteProductCommand : IRequest<AppResponse>
{
    public ulong Id { get; set; }
}
