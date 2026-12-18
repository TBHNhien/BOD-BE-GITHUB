using System.ComponentModel.DataAnnotations;
using Domain.Entities.Base;
using Domain.Entities.System;
using Domain.Enums;

namespace Domain.Entities.Business;

public class CrmLead : DeletionAuditedEntity
{
    public string Code { get; set; } = string.Empty;
    public string? Name { get; set; }
    public string CompanyName { get; set; } = string.Empty;
    public string? ContactName { get; set; }
    [EmailAddress] public string? Email { get; set; }
    public string? Phone { get; set; }
    public CrmLeadSource Source { get; set; } = CrmLeadSource.MANUAL;
    public string NeedDescription { get; set; } = string.Empty;
    public ulong? IndustryId { get; set; }
    public CrmLeadPriority Priority { get; set; } = CrmLeadPriority.MEDIUM;
    public CrmLeadStatus Status { get; set; } = CrmLeadStatus.NEW;
    public DateTime? ConvertedAt { get; set; }
    public ulong? OwnerUserId { get; set; }
    public ulong? PartnerId { get; set; }
    public string? Notes { get; set; }

    public Industry? Industry { get; set; }
    public ApplicationUser? OwnerUser { get; set; }
    public Partner? Partner { get; set; }
    public IList<CrmLeadIndustry> LeadIndustries { get; set; } = [];
    public IList<CrmOpportunity> Opportunities { get; set; } = [];
}
