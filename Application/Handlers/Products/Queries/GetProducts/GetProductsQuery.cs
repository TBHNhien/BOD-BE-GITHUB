using Application.Common.Models;
using Application.Handlers.Products.DTOs;
using Application.Interfaces.Paginate;
using MediatR;

namespace Application.Handlers.Products.Queries.GetProducts;

public class GetProductsQuery : PaginationRequest, IRequest<AppResponse<IPaginate<ProductResponse>>>
{
    public string? Search { get; set => field = value?.Trim(); }
    public string? Status { get; set => field = value?.Trim(); }
    public string? PricingModel { get; set => field = value?.Trim(); }
    public ulong? OwnerUserId { get; set; }
    public ulong? IndustryId { get; set; }
}
