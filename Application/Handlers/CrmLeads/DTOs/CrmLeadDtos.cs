using Application.Handlers.CrmAnalytics.DTOs;
using Application.Handlers.Partners.DTOs;
using Domain.Enums;

namespace Application.Handlers.CrmLeads.DTOs;

public class CrmLeadListItemResponse
{
    public ulong Id { get; set; }
    public string Code { get; set; } = string.Empty;
    public string? Name { get; set; }
    public string CompanyName { get; set; } = string.Empty;
    public string? ContactName { get; set; }
    public string? Email { get; set; }
    public string? Phone { get; set; }
    public string Source { get; set; } = string.Empty;
    public string NeedDescription { get; set; } = string.Empty;
    public string? NeedDescriptionLabel { get; set; }
    public ulong? IndustryId { get; set; }
    public string? IndustryName { get; set; }
    public List<ulong> IndustryIds { get; set; } = [];
    public List<CrmIndustryItemDto> Industries { get; set; } = [];
    public string Priority { get; set; } = string.Empty;
    public string Status { get; set; } = string.Empty;
    public ulong? OwnerUserId { get; set; }
    public string? OwnerName { get; set; }
    /// <summary>Id file ảnh của người phụ trách; xem ảnh qua GET /users/{ownerUserId}/avatar.</summary>
    public ulong? OwnerAvatarFileId { get; set; }
    public ulong? PartnerId { get; set; }
    public string? PartnerCode { get; set; }
    public string? PartnerName { get; set; }
    public string? PartnerStatus { get; set; }
    public string? RepresentativeName { get; set; }
    public decimal TotalExpectedValue { get; set; }
    public DateTime? ConvertedAt { get; set; }
    /// <summary>Stage của Opty đại diện cho Lead: ưu tiên CLOSED_WON, rồi Opty đang mở mới nhất, cuối cùng CLOSED_LOST. Null khi chưa có Opty.</summary>
    public string? ConvertedOpportunityStage { get; set; }
    public DateTime? CreatedAt { get; set; }
    public DateTime? UpdatedAt { get; set; }
}

public class CrmLeadOpportunitySummaryDto
{
    public ulong Id { get; set; }
    public string Code { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;
    public string Stage { get; set; } = string.Empty;
    public string StageLabel { get; set; } = string.Empty;
    public decimal ExpectedValue { get; set; }
    public int Probability { get; set; }
    public DateTime? CreatedAt { get; set; }
    public DateOnly? ClosedAt { get; set; }
}

public class CrmLeadDetailResponse : CrmLeadListItemResponse
{
    public string? Notes { get; set; }
    public List<PartnerContactResponse> Contacts { get; set; } = [];
    public List<CrmLeadOpportunitySummaryDto> Opportunities { get; set; } = [];
}

public class CrmLeadCreatedResponse
{
    public ulong Id { get; set; }
    public string Code { get; set; } = string.Empty;
    public string? Name { get; set; }
    public ulong? PartnerId { get; set; }
    public string? PartnerCode { get; set; }
    public string? PartnerName { get; set; }
    public string? PartnerStatus { get; set; }
    public string? RepresentativeName { get; set; }
    public bool PartnerCreated { get; set; }
}

public class ConvertCrmLeadResultDto
{
    public ulong LeadId { get; set; }
    public string LeadCode { get; set; } = string.Empty;
    public ulong OpportunityId { get; set; }
    public string OpportunityCode { get; set; } = string.Empty;
    public string OpportunityName { get; set; } = string.Empty;
    public string Stage { get; set; } = nameof(CrmPipelineStage.DISCOVERY);
    public string WorkflowStep { get; set; } = nameof(CrmWorkflowStep.QUALIFY);
    public ulong? PartnerId { get; set; }
    public string? PartnerCode { get; set; }
    public string? PartnerName { get; set; }
    public string? PartnerStatus { get; set; }
    public string? RepresentativeName { get; set; }
    public bool PartnerActivated { get; set; }
    public DateTime? ConvertedAt { get; set; }
}

public class ConvertCrmLeadToCustomerResultDto
{
    public ulong LeadId { get; set; }
    public string LeadCode { get; set; } = string.Empty;
    public ulong OpportunityId { get; set; }
    public string OpportunityCode { get; set; } = string.Empty;
    public string OpportunityName { get; set; } = string.Empty;
    public string Stage { get; set; } = nameof(CrmPipelineStage.CLOSED_WON);
    public ulong PartnerId { get; set; }
    public string PartnerCode { get; set; } = string.Empty;
    public string PartnerName { get; set; } = string.Empty;
    public bool PartnerCreated { get; set; }
    public ulong? ProjectId { get; set; }
    public decimal FinalValue { get; set; }
    public DateOnly ClosedAt { get; set; }
    public DateTime? ConvertedAt { get; set; }
}
