using Application.Handlers.Partners.DTOs;
using Application.Interfaces.Paginate;

namespace Application.Handlers.CrmAnalytics.DTOs;

public class CrmFunnelResponse
{
    public DateOnly? FromDate { get; set; }
    public DateOnly? ToDate { get; set; }
    public int LeadCount { get; set; }
    public int ConvertedLeadCount { get; set; }
    public int OpportunityCount { get; set; }
    public int WonOpportunityCount { get; set; }
    public int WonProjectCount { get; set; }
    public int WonSaasCount { get; set; }
    public int LostOpportunityCount { get; set; }
    public int CustomerCount { get; set; }
    public int NewCustomerCount { get; set; }
    public decimal LeadToOpportunityRate { get; set; }
    public decimal OpportunityToCustomerRate { get; set; }
    public decimal OpportunityToProjectRate { get; set; }
    public int OpenPipelineCount { get; set; }
    public decimal TotalPipelineValue { get; set; }
    public decimal WeightedPipelineValue { get; set; }
    public decimal WonValue { get; set; }
    public List<CrmFunnelStageDto> StageBreakdowns { get; set; } = [];
    public int TrendYear { get; set; }
    public CrmFunnelMonthlySummaryDto MonthlySummary { get; set; } = new();
    public List<CrmFunnelMonthlyPointDto> MonthlyTrend { get; set; } = [];
}

public class CrmFunnelMonthlySummaryDto
{
    public int Year { get; set; }
    public int LeadCount { get; set; }
    public decimal LeadPercentage { get; set; }
    public int OpportunityCount { get; set; }
    public decimal OpportunityPercentage { get; set; }
    public int WonOpportunityCount { get; set; }
    public decimal WonPercentage { get; set; }
    public int WonProjectCount { get; set; }
    public int WonSaasCount { get; set; }
}

public class CrmFunnelMonthlyPointDto
{
    public int Month { get; set; }
    public string Label { get; set; } = string.Empty;
    public int LeadCount { get; set; }
    public int OpportunityCount { get; set; }
    public int WonOpportunityCount { get; set; }
    public int WonProjectCount { get; set; }
    public int WonSaasCount { get; set; }
}

public class CrmFunnelStageDto
{
    public string Stage { get; set; } = string.Empty;
    public string StageLabel { get; set; } = string.Empty;
    public string WorkflowStep { get; set; } = string.Empty;
    public int Count { get; set; }
    public decimal TotalValue { get; set; }
    public decimal WeightedValue { get; set; }
}

public class CrmCustomerCreatedResponse
{
    public ulong Id { get; set; }
    public string Code { get; set; } = string.Empty;
}

public class CrmCustomerPortfolioResponse
{
    public int Year { get; set; }
    public int TotalCustomers { get; set; }
    public int NewCustomersInPeriod { get; set; }
    public decimal? AnnualRevenue { get; set; }
    public int OpenCrossSellCount { get; set; }
    public IPaginate<CrmCustomerPortfolioItemDto> Customers { get; set; } = null!;
}

public record CrmIndustryItemDto(ulong Id, string Code, string Name);

public class CrmCustomerPortfolioItemDto
{
    public ulong Id { get; set; }
    public string Code { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;
    public ulong? LogoFileId { get; set; }
    public string PartnerType { get; set; } = string.Empty;
    public bool IsCustomer { get; set; }
    public bool IsDigitalTransformation { get; set; }
    public ulong? ProvinceId { get; set; }
    public string? ProvinceCode { get; set; }
    public string? ProvinceName { get; set; }
    public string? TaxCode { get; set; }
    public string? RepresentativeName { get; set; }
    public string? Email { get; set; }
    public string? Phone { get; set; }
    public string Status { get; set; } = string.Empty;
    public DateOnly? OnboardedDate { get; set; }
    public ulong? IndustryId { get; set; }
    public string? IndustryName { get; set; }
    public List<ulong> IndustryIds { get; set; } = [];
    public List<CrmIndustryItemDto> Industries { get; set; } = [];
    public ulong? OwnerUserId { get; set; }
    public string? OwnerName { get; set; }
    public int ProjectCount { get; set; }
    public int SaasProductCount { get; set; }
    public int OpenOpportunityCount { get; set; }
    public decimal? TotalRevenue { get; set; }
}

public class CrmCustomer360Response
{
    public ulong Id { get; set; }
    public string Code { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;
    public ulong? LogoFileId { get; set; }
    public string PartnerType { get; set; } = string.Empty;
    public bool IsCustomer { get; set; }
    public bool IsDigitalTransformation { get; set; }
    public ulong? ProvinceId { get; set; }
    public string? ProvinceCode { get; set; }
    public string? ProvinceName { get; set; }
    public string? TaxCode { get; set; }
    public string? RepresentativeName { get; set; }
    public string? Email { get; set; }
    public string? Phone { get; set; }
    public string? Address { get; set; }
    public string? Notes { get; set; }
    public string Status { get; set; } = string.Empty;
    public DateOnly? OnboardedDate { get; set; }
    public ulong? IndustryId { get; set; }
    public string? IndustryName { get; set; }
    public List<ulong> IndustryIds { get; set; } = [];
    public List<CrmIndustryItemDto> Industries { get; set; } = [];
    public ulong? OwnerUserId { get; set; }
    public string? OwnerName { get; set; }
    public CrmCustomerRevenueSummaryDto RevenueSummary { get; set; } = new();
    public List<PartnerContactResponse> Contacts { get; set; } = [];
    public List<CrmCustomerProjectDto> Projects { get; set; } = [];
    public List<CrmCustomerSaasProductDto> SaasProducts { get; set; } = [];
    public List<CrmCustomerOpportunityDto> Opportunities { get; set; } = [];
    public List<CrmCustomerLeadDto> Leads { get; set; } = [];
}

public class CrmCustomerRevenueSummaryDto
{
    public decimal? ProjectContractRevenue { get; set; }
    public decimal NonProjectWonValue { get; set; }
    public decimal? TotalRevenue { get; set; }
    public decimal OpenPipelineValue { get; set; }
}

public class CrmCustomerProjectDto
{
    public ulong ProjectId { get; set; }
    public string Code { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;
    public string Status { get; set; } = string.Empty;
    public string ScheduleStatus { get; set; } = string.Empty;
    public decimal? ProgressPercent { get; set; }
    public string RelationType { get; set; } = string.Empty;
    public decimal? ContractRevenue { get; set; }
    public DateOnly? StartDate { get; set; }
    public DateOnly? PlannedEndDate { get; set; }
}

public class CrmCustomerSaasProductDto
{
    public ulong ProductId { get; set; }
    public string Code { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;
    public string? PricingModel { get; set; }
    public string Status { get; set; } = string.Empty;
    public string RelationType { get; set; } = string.Empty;
}

public class CrmCustomerOpportunityDto
{
    public ulong Id { get; set; }
    public string Code { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;
    public string OpportunityType { get; set; } = string.Empty;
    public string Stage { get; set; } = string.Empty;
    public string StageLabel { get; set; } = string.Empty;
    public decimal ExpectedValue { get; set; }
    public int Probability { get; set; }
    public DateOnly? ExpectedCloseDate { get; set; }
    public DateOnly? ClosedAt { get; set; }
    public ulong? ProjectId { get; set; }
    public ulong? SaasSubscriptionId { get; set; }
    public string? NeedDescription { get; set; }
    public string? NeedDescriptionLabel { get; set; }
}

public class CrmCustomerLeadDto
{
    public ulong Id { get; set; }
    public string Code { get; set; } = string.Empty;
    public string? Name { get; set; }
    public string CompanyName { get; set; } = string.Empty;
    public string Source { get; set; } = string.Empty;
    public string NeedDescription { get; set; } = string.Empty;
    public string Priority { get; set; } = string.Empty;
    public string Status { get; set; } = string.Empty;
    public DateTime? ConvertedAt { get; set; }
    public string? ConvertedOpportunityStage { get; set; }
    public DateTime? CreatedAt { get; set; }
}

public class CrmStatusBreakdownResponse
{
    public DateOnly? FromDate { get; set; }
    public DateOnly? ToDate { get; set; }
    public CrmLeadStatusBreakdownDto Leads { get; set; } = new();
    public CrmOpportunityStageBreakdownDto Opportunities { get; set; } = new();
    public CrmCustomerStatusBreakdownDto Customers { get; set; } = new();
}

public class CrmLeadStatusBreakdownDto
{
    public int Total { get; set; }
    public List<CrmStatusCountItemDto> Items { get; set; } = [];
}

public class CrmOpportunityStageBreakdownDto
{
    public int Total { get; set; }
    public decimal TotalValue { get; set; }
    public List<CrmOpportunityStageCountItemDto> Items { get; set; } = [];
}

public class CrmCustomerStatusBreakdownDto
{
    public int Total { get; set; }
    public List<CrmStatusCountItemDto> Items { get; set; } = [];
}

public class CrmStatusCountItemDto
{
    public string Status { get; set; } = string.Empty;
    public string Label { get; set; } = string.Empty;
    public int Count { get; set; }
    public decimal Percentage { get; set; }
}

public class CrmOpportunityStageCountItemDto : CrmStatusCountItemDto
{
    public decimal TotalValue { get; set; }
}
