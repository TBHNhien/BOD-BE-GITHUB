using Application.Handlers.Partners.DTOs;

namespace Application.Handlers.CrmOpportunities.DTOs;

public class CrmOpportunityListItemResponse
{
    public ulong Id { get; set; }
    public string Code { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;
    public ulong? LeadId { get; set; }
    public string? LeadCode { get; set; }
    public string? LeadName { get; set; }
    public string? LeadCompanyName { get; set; }
    public ulong? PartnerId { get; set; }
    public string? PartnerCode { get; set; }
    public string? PartnerName { get; set; }
    public string? RepresentativeName { get; set; }
    public ulong? ProjectId { get; set; }
    public string? ProjectCode { get; set; }
    public string? ProjectName { get; set; }
    public ulong? SaasSubscriptionId { get; set; }
    public ulong? SaasProductId { get; set; }
    public string? SaasProductName { get; set; }
    public ulong? SaasCategoryId { get; set; }
    public string? SaasCategoryName { get; set; }
    public ulong? SaasContractId { get; set; }
    public decimal? Cost { get; set; }
    public string? CostNote { get; set; }
    public string? NeedDescription { get; set; }
    public string? NeedDescriptionLabel { get; set; }
    public string OpportunityType { get; set; } = string.Empty;
    public string Stage { get; set; } = string.Empty;
    public string StageLabel { get; set; } = string.Empty;
    public string WorkflowStep { get; set; } = string.Empty;
    public decimal ExpectedValue { get; set; }
    public decimal WeightedValue { get; set; }
    public int Probability { get; set; }
    public DateOnly? ExpectedCloseDate { get; set; }
    public DateOnly? ClosedAt { get; set; }
    public ulong? OwnerUserId { get; set; }
    public string? OwnerName { get; set; }
    /// <summary>Id file ảnh của người phụ trách; xem ảnh qua GET /users/{ownerUserId}/avatar.</summary>
    public ulong? OwnerAvatarFileId { get; set; }
    public DateTime? CreatedAt { get; set; }
    public DateTime? UpdatedAt { get; set; }
}

public class CrmOpportunityStageHistoryResponse
{
    public ulong Id { get; set; }
    public string? FromStage { get; set; }
    public string ToStage { get; set; } = string.Empty;
    public decimal ExpectedValue { get; set; }
    public int Probability { get; set; }
    public ulong? ChangedByUserId { get; set; }
    public string? ChangedByName { get; set; }
    public DateTime ChangedAt { get; set; }
    public string? Notes { get; set; }
}

public class CrmOpportunityDetailResponse : CrmOpportunityListItemResponse
{
    public string? LostReason { get; set; }
    public string? Notes { get; set; }
    public List<PartnerContactResponse> Contacts { get; set; } = [];
    public List<CrmOpportunityStageHistoryResponse> StageHistories { get; set; } = [];
}

public class CrmOpportunityPipelineResponse
{
    public int TotalOpenCount { get; set; }
    public decimal TotalPipelineValue { get; set; }
    public decimal TotalWeightedValue { get; set; }
    public List<CrmOpportunityPipelineColumnDto> Columns { get; set; } = [];
}

public class CrmOpportunityPipelineColumnDto
{
    public string Stage { get; set; } = string.Empty;
    public string StageLabel { get; set; } = string.Empty;
    public string WorkflowStep { get; set; } = string.Empty;
    public int Count { get; set; }
    public decimal TotalValue { get; set; }
    public decimal WeightedValue { get; set; }
    public List<CrmOpportunityListItemResponse> Items { get; set; } = [];
}

public class CrmOpportunityCreatedResponse
{
    public ulong Id { get; set; }
    public string Code { get; set; } = string.Empty;
}

public class CloseWonCrmOpportunityResultDto
{
    public ulong OpportunityId { get; set; }
    public string OpportunityCode { get; set; } = string.Empty;
    public ulong PartnerId { get; set; }
    public string PartnerCode { get; set; } = string.Empty;
    public string PartnerName { get; set; } = string.Empty;
    public string? PartnerStatus { get; set; }
    public bool PartnerCreated { get; set; }
    public bool PartnerActivated { get; set; }
    public ulong? ProjectId { get; set; }
    public string? ProjectCode { get; set; }
    public string? ProjectName { get; set; }
    public bool ProjectCreated { get; set; }
    public string? NeedDescription { get; set; }
    public string? NeedDescriptionLabel { get; set; }
    public ulong? SaasSubscriptionId { get; set; }
    public ulong? SaasProductId { get; set; }
    public string? SaasProductName { get; set; }
    public ulong? SaasCategoryId { get; set; }
    public string? SaasCategoryName { get; set; }
    public bool SaasSubscriptionCreated { get; set; }
    public ulong? SaasContractId { get; set; }
    public decimal? Cost { get; set; }
    public string? CostNote { get; set; }
    public decimal FinalValue { get; set; }
    public DateOnly ClosedAt { get; set; }
}

public class UpdateCrmOpportunityStageResultDto
{
    public ulong OpportunityId { get; set; }
    public string OpportunityCode { get; set; } = string.Empty;
    public string Stage { get; set; } = string.Empty;
    public string StageLabel { get; set; } = string.Empty;
    public string WorkflowStep { get; set; } = string.Empty;
    public decimal ExpectedValue { get; set; }
    public int Probability { get; set; }
    public DateOnly? ClosedAt { get; set; }
    public ulong? PartnerId { get; set; }
    public string? PartnerCode { get; set; }
    public string? PartnerName { get; set; }
    public string? RepresentativeName { get; set; }
    public string? PartnerStatus { get; set; }
    public bool PartnerCreated { get; set; }
    public bool PartnerActivated { get; set; }
    public ulong? ProjectId { get; set; }
    public string? ProjectCode { get; set; }
    public string? ProjectName { get; set; }
    public bool ProjectCreated { get; set; }
    public string? NeedDescription { get; set; }
    public string? NeedDescriptionLabel { get; set; }
    public ulong? SaasSubscriptionId { get; set; }
    public ulong? SaasProductId { get; set; }
    public string? SaasProductName { get; set; }
    public ulong? SaasCategoryId { get; set; }
    public string? SaasCategoryName { get; set; }
    public bool SaasSubscriptionCreated { get; set; }
    public string? LostReason { get; set; }
}
