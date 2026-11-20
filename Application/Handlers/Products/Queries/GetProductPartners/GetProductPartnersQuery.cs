using Application.Common.Models;
using Application.Handlers.Products.DTOs;
using MediatR;

namespace Application.Handlers.Products.Queries.GetProductPartners;

public class GetProductPartnersQuery : IRequest<AppResponse<List<ProductPartnerResponse>>>
{
    public ulong Id { get; set; }
}
