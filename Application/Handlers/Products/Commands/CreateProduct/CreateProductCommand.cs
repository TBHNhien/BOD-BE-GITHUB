using Application.Common.Models;
using Application.Handlers.Products.DTOs;
using MediatR;

namespace Application.Handlers.Products.Commands.CreateProduct;

public class CreateProductCommand : IRequest<AppResponse<ProductResponse>>
{
    public string? Code { get; set => field = string.IsNullOrWhiteSpace(value) ? null : value.Trim(); }
    public string Name { get; set => field = value?.Trim() ?? string.Empty; } = string.Empty;
    public string? Description { get; set => field = value?.Trim(); }
    public string Status { get; set => field = value?.Trim() ?? string.Empty; } = string.Empty;
    public string? PricingModel { get; set => field = value?.Trim(); }
    public ulong? OwnerUserId { get; set; }
    public ulong[]? IndustryIds { get; set; }
    public ulong[]? PartnerIds { get; set; }
    public ProductPartnerLinkRequest[]? Partners { get; set; }
    public string? DemoUrl { get; set => field = value?.Trim(); }
    public decimal? InitialCost { get; set; }
    public DateOnly? InitialCostDate { get; set; }
    public string? InitialCostNote { get; set => field = string.IsNullOrWhiteSpace(value) ? null : value.Trim(); }
}
