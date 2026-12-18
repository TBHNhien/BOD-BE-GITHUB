using Domain.Entities.Business;
using Mapster;

namespace Application.Handlers.Products.DTOs;

public class ProductResponse
{
    public ulong Id { get; set; }
    public string Code { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;
    public string? Description { get; set; }
    public string Status { get; set; } = string.Empty;
    public string? PricingModel { get; set; }
    public ulong? OwnerUserId { get; set; }
    public string? DemoUrl { get; set; }
    public decimal? InitialCost { get; set; }
    public DateOnly? InitialCostDate { get; set; }
    public string? InitialCostNote { get; set; }
    public ulong? LogoFileId { get; set; }
    public ulong? CreatorId { get; set; }
    public DateTime? CreatedAt { get; set; }
    public ulong? LastModifierId { get; set; }
    public DateTime? LastModifiedAt { get; set; }
    public List<ProductIndustryResponse> Industries { get; set; } = [];
    public List<ProductPartnerResponse> Partners { get; set; } = [];

    private class Mapping : IRegister
    {
        public void Register(TypeAdapterConfig config) =>
            config.NewConfig<Product, ProductResponse>()
                .Map(dest => dest.Partners, src => src.ProductPartners
                    .Where(link => link.Partner.DeletedAt == null)
                    .OrderBy(link => link.PartnerId).ThenBy(link => link.RelationType)
                    .Select(link => new ProductPartnerResponse(
                        link.PartnerId, link.Partner.Code, link.Partner.Name, link.RelationType, link.Notes))
                    .ToList())
                .Map(dest => dest.Industries, src => src.ProductIndustries
                    .Where(link => link.Industry.DeletedAt == null)
                    .OrderBy(link => link.IndustryId)
                    .Select(link => new ProductIndustryResponse(link.IndustryId, link.Industry.Code, link.Industry.Name))
                    .ToList());
    }
}

public record ProductIndustryResponse(ulong Id, string Code, string Name);
