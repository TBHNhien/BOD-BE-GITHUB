using Application.Common.Models;
using Application.Handlers.Products.DTOs;
using MediatR;

namespace Application.Handlers.Products.Queries.GetProductDetails;

public class GetProductDetailsQuery : IRequest<AppResponse<ProductResponse>>
{
    public ulong Id { get; set; }
}
