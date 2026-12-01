using Domain.Entities.Base;
using Domain.Entities.System;
using Domain.Enums;

namespace Domain.Entities.Business;

public class CrmOpportunityStageHistory : BaseEntity
{
    public ulong OpportunityId { get; set; }
    public CrmPipelineStage? FromStage { get; set; }
    public CrmPipelineStage ToStage { get; set; }
    public decimal ExpectedValue { get; set; }
    public int Probability { get; set; }
    public ulong? ChangedByUserId { get; set; }
    public DateTime ChangedAt { get; set; }
    public string? Notes { get; set; }

    public CrmOpportunity? Opportunity { get; set; }
    public ApplicationUser? ChangedByUser { get; set; }
}
