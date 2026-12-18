using System.ComponentModel.DataAnnotations;
using Domain.Entities.Base;
using Domain.Entities.System;

namespace Domain.Entities.Business;

public class Product : DeletionAuditedEntity
{
    public string Code { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;
    public string? Description { get; set; }
    public string Status { get; set; } = string.Empty;
    public string? PricingModel { get; set; }
    public ulong? OwnerUserId { get; set; }
    [Url] public string? DemoUrl { get; set; }
    /// <summary>Initial development/investment cost of the product (VND, manually entered).</summary>
    public decimal? InitialCost { get; set; }
    /// <summary>Attribution date for the initial cost.</summary>
    public DateOnly? InitialCostDate { get; set; }
    public string? InitialCostNote { get; set; }
    public ulong? LogoFileId { get; set; }

    public ApplicationUser? OwnerUser { get; set; }
    public FileAttachment? LogoFile { get; set; }
    public IList<ProjectProduct> ProjectProducts { get; set; } = [];
    public IList<ProductIndustry> ProductIndustries { get; set; } = [];
    public IList<ProductPartner> ProductPartners { get; set; } = [];
    public IList<SaasCategory> SaasCategories { get; set; } = [];
    public IList<SaasSubscription> SaasSubscriptions { get; set; } = [];
    public IList<SaasContract> SaasContracts { get; set; } = [];
    public IList<ProductDocument> Documents { get; set; } = [];
}
