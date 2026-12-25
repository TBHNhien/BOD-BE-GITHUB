using System.ComponentModel.DataAnnotations;
using Domain.Entities.Base;
using Domain.Entities.System;

namespace Domain.Entities.Business;

public class Partner : DeletionAuditedEntity
{
    public string Code { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;
    public string PartnerType { get; set; } = string.Empty;
    public string? RepresentativeName { get; set; }
    [EmailAddress] public string? Email { get; set; }
    public string? Phone { get; set; }
    public string? Address { get; set; }
    public string? Notes { get; set; }
    public string Status { get; set; } = string.Empty;

    // CRM extensions (unified Partner/Customer profile)
    public string? TaxCode { get; set; }
    public bool IsCustomer { get; set; }
    public bool IsDigitalTransformation { get; set; }
    public ulong? ProvinceId { get; set; }
    public DateOnly? OnboardedDate { get; set; }
    public ulong? IndustryId { get; set; }
    public ulong? OwnerUserId { get; set; }
    public ulong? LogoFileId { get; set; }

    public VietnamProvince? Province { get; set; }
    public Industry? Industry { get; set; }
    public ApplicationUser? OwnerUser { get; set; }
    public FileAttachment? LogoFile { get; set; }
    public IList<PartnerContact> Contacts { get; set; } = [];
    public IList<ProjectPartner> ProjectPartners { get; set; } = [];
    public IList<ProductPartner> ProductPartners { get; set; } = [];
    public IList<PartnerIndustry> PartnerIndustries { get; set; } = [];
    public IList<SaasSubscription> SaasSubscriptions { get; set; } = [];
    public IList<CrmLead> Leads { get; set; } = [];
    public IList<CrmOpportunity> Opportunities { get; set; } = [];
}
