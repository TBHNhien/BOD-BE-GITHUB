using Domain.Entities.Business;
using Mapster;

namespace Application.Handlers.Partners.DTOs;

public class PartnerResponse
{
    public ulong Id { get; set; }
    public string Code { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;
    public string PartnerType { get; set; } = string.Empty;
    public string? RepresentativeName { get; set; }
    public string? Email { get; set; }
    public string? Phone { get; set; }
    public string? Address { get; set; }
    public string Status { get; set; } = string.Empty;
    public bool IsCustomer { get; set; }
    public bool IsDigitalTransformation { get; set; }
    public ulong? ProvinceId { get; set; }
    public string? ProvinceCode { get; set; }
    public string? ProvinceName { get; set; }
    public DateTime? CreatedAt { get; set; }
    public DateTime? UpdatedAt { get; set; }

    private class Mapping : IRegister
    {
        public void Register(TypeAdapterConfig config)
        {
            config.NewConfig<Partner, PartnerResponse>()
                .Map(dest => dest.ProvinceCode, src => src.Province != null ? src.Province.Code : null)
                .Map(dest => dest.ProvinceName, src => src.Province != null ? src.Province.Name : null)
                .Map(dest => dest.UpdatedAt, src => src.LastModifiedAt);

            // List relationships are loaded in two batches after Partner pagination.
            config.NewConfig<Partner, PartnerListItemResponse>()
                .Inherits<Partner, PartnerResponse>()
                .Ignore(dest => dest.Products)
                .Ignore(dest => dest.Projects)
                .Ignore(dest => dest.ProductCount)
                .Ignore(dest => dest.ProjectCount);

            config.NewConfig<Partner, PartnerDetailResponse>()
                .Inherits<Partner, PartnerResponse>()
                .Map(dest => dest.Products, src => src.ProductPartners
                    .OrderBy(link => link.ProductId).ThenBy(link => link.RelationType)
                    .Select(link => new PartnerProductDetailResponse(
                        link.ProductId, link.Product.Code, link.Product.Name,
                        link.Product.PricingModel, link.Product.Status, link.RelationType))
                    .ToList())
                .Map(dest => dest.Projects, src => src.ProjectPartners
                    .OrderBy(link => link.ProjectId).ThenBy(link => link.RelationType)
                    .Select(link => new PartnerProjectDetailResponse(
                        link.ProjectId, link.Project.Code, link.Project.Name, link.Project.Status, link.RelationType))
                    .ToList())
                .Map(dest => dest.Contacts, src => src.Contacts
                    .OrderBy(c => c.Name).ThenBy(c => c.Id)
                    .Select(c => new PartnerContactResponse(
                        c.Id, c.PartnerId, c.Name, c.Title, c.Phone, c.Email, c.Notes, c.CreatedAt, c.LastModifiedAt))
                    .ToList());
        }
    }
}

public class PartnerListItemResponse : PartnerResponse
{
    public List<PartnerRelationshipSummaryResponse> Products { get; set; } = [];
    public List<PartnerRelationshipSummaryResponse> Projects { get; set; } = [];
    public int ProductCount { get; set; }
    public int ProjectCount { get; set; }
}

public class PartnerDetailResponse : PartnerResponse
{
    public List<PartnerProductDetailResponse> Products { get; set; } = [];
    public List<PartnerProjectDetailResponse> Projects { get; set; } = [];
    public List<PartnerContactResponse> Contacts { get; set; } = [];
    public string? Notes { get; set; }
    public ulong? CreatorId { get; set; }
    public ulong? LastModifierId { get; set; }
}
