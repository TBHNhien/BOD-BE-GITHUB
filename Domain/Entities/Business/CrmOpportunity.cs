using Domain.Entities.Base;
using Domain.Entities.System;
using Domain.Enums;

namespace Domain.Entities.Business;

public class CrmOpportunity : DeletionAuditedEntity
{
    public string Code { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;
    public ulong? LeadId { get; set; }
    public ulong? PartnerId { get; set; }
    public CrmOpportunityType OpportunityType { get; set; } = CrmOpportunityType.NEW_BUSINESS;
    public CrmPipelineStage Stage { get; set; } = CrmPipelineStage.DISCOVERY;
    public decimal ExpectedValue { get; set; }
    public int Probability { get; set; } = 20;
    public DateOnly? ExpectedCloseDate { get; set; }
    public DateOnly? ClosedAt { get; set; }
    public string? LostReason { get; set; }
    public ulong? ProjectId { get; set; }
    public ulong? SaasSubscriptionId { get; set; }
    public string? NeedDescription { get; set; }
    /// <summary>Confirmed implementation/integration cost for a MebiOS/SaaS opportunity (VND, manually entered).</summary>
    public decimal? Cost { get; set; }
    public string? CostNote { get; set; }
    public ulong? OwnerUserId { get; set; }
    public string? Notes { get; set; }

    public CrmLead? Lead { get; set; }
    public Partner? Partner { get; set; }
    public Project? Project { get; set; }
    public SaasSubscription? SaasSubscription { get; set; }
    public SaasContract? SaasContract { get; set; }
    public ApplicationUser? OwnerUser { get; set; }
    public IList<CrmOpportunityStageHistory> StageHistories { get; set; } = [];
}
