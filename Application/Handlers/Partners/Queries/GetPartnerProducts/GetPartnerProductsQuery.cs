using Application.Common.Models;
using Application.Handlers.Partners.DTOs;
using MediatR;

namespace Application.Handlers.Partners.Queries.GetPartnerProducts;

public class GetPartnerProductsQuery : IRequest<AppResponse<List<PartnerProductResponse>>>
{
    public ulong Id { get; set; }
}
