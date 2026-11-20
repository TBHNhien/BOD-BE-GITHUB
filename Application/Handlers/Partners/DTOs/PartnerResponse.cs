using Domain.Entities.Business;
using Mapster;

namespace Application.Handlers.Partners.DTOs;

public class PartnerListItemResponse
{
    public ulong Id { get; set; }
    public string Code { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;
    public string PartnerType { get; set; } = string.Empty;
    public string? ContactName { get; set; }
    public string? Email { get; set; }
    public string? Phone { get; set; }
    public string? Address { get; set; }
    public string Status { get; set; } = string.Empty;
    public DateTime? CreatedAt { get; set; }
    public DateTime? UpdatedAt { get; set; }

    private class Mapping : IRegister
    {
        public void Register(TypeAdapterConfig config)
        {
            config.NewConfig<Partner, PartnerListItemResponse>()
                .Map(dest => dest.UpdatedAt, src => src.LastModifiedAt);

            config.NewConfig<Partner, PartnerDetailResponse>()
                .Inherits<Partner, PartnerListItemResponse>()
                .Map(dest => dest.Products, src => src.ProductPartners
                    .OrderBy(link => link.ProductId).ThenBy(link => link.RelationType)
                    .Select(link => new PartnerProductResponse(
                        link.ProductId, link.Product.Code, link.Product.Name, link.RelationType, link.Notes))
                    .ToList());
        }
    }
}

public class PartnerDetailResponse : PartnerListItemResponse
{
    public List<PartnerProductResponse> Products { get; set; } = [];
    public string? Notes { get; set; }
    public ulong? CreatorId { get; set; }
    public ulong? LastModifierId { get; set; }
}
