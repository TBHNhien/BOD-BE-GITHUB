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

    public ApplicationUser? OwnerUser { get; set; }
    public IList<ProjectProduct> ProjectProducts { get; set; } = [];
    public IList<ProductIndustry> ProductIndustries { get; set; } = [];
    public IList<ProductPartner> ProductPartners { get; set; } = [];
    public IList<ProductAiModel> AiModels { get; set; } = [];
    public IList<SaasCategoryProduct> SaasCategoryProducts { get; set; } = [];
    public IList<SaasSubscription> SaasSubscriptions { get; set; } = [];
}
