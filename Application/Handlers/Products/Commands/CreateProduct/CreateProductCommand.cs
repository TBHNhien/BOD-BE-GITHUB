using Application.Common.Models;
using Application.Handlers.Products.DTOs;
using MediatR;

namespace Application.Handlers.Products.Commands.CreateProduct;

public class CreateProductCommand : IRequest<AppResponse>
{
    public string Code { get; set => field = value?.Trim() ?? string.Empty; } = string.Empty;
    public string Name { get; set => field = value?.Trim() ?? string.Empty; } = string.Empty;
    public string? Description { get; set => field = value?.Trim(); }
    public string Status { get; set => field = value?.Trim() ?? string.Empty; } = string.Empty;
    public string? PricingModel { get; set => field = value?.Trim(); }
    public ulong? OwnerUserId { get; set; }
    public ulong[]? IndustryIds { get; set; }
    public ProductPartnerLinkRequest[]? Partners { get; set; }
    public string? DemoUrl { get; set => field = value?.Trim(); }
}
