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
    public int LostOpportunityCount { get; set; }
    public int CustomerCount { get; set; }
    public int NewCustomerCount { get; set; }
    public decimal LeadToOpportunityRate { get; set; }
    public decimal OpportunityToCustomerRate { get; set; }
    public int OpenPipelineCount { get; set; }
    public decimal TotalPipelineValue { get; set; }
    public decimal WeightedPipelineValue { get; set; }
    public decimal WonValue { get; set; }
    public List<CrmFunnelStageDto> StageBreakdowns { get; set; } = [];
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

public class CrmCustomerPortfolioResponse
{
    public int Year { get; set; }
    public int TotalCustomers { get; set; }
    public int NewCustomersInPeriod { get; set; }
    public decimal AnnualRevenue { get; set; }
    public int OpenCrossSellCount { get; set; }
    public IPaginate<CrmCustomerPortfolioItemDto> Customers { get; set; } = null!;
}

public class CrmCustomerPortfolioItemDto
{
    public ulong Id { get; set; }
    public string Code { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;
    public string PartnerType { get; set; } = string.Empty;
    public string? TaxCode { get; set; }
    public string? ContactName { get; set; }
    public string? Email { get; set; }
    public string? Phone { get; set; }
    public string Status { get; set; } = string.Empty;
    public DateOnly? OnboardedDate { get; set; }
    public ulong? IndustryId { get; set; }
    public string? IndustryName { get; set; }
    public ulong? OwnerUserId { get; set; }
    public string? OwnerName { get; set; }
    public int ProjectCount { get; set; }
    public int SaasProductCount { get; set; }
    public int OpenOpportunityCount { get; set; }
    public decimal TotalRevenue { get; set; }
}

public class CrmCustomer360Response
{
    public ulong Id { get; set; }
    public string Code { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;
    public string PartnerType { get; set; } = string.Empty;
    public bool IsCustomer { get; set; }
    public string? TaxCode { get; set; }
    public string? ContactName { get; set; }
    public string? Email { get; set; }
    public string? Phone { get; set; }
    public string? Address { get; set; }
    public string? Notes { get; set; }
    public string Status { get; set; } = string.Empty;
    public DateOnly? OnboardedDate { get; set; }
    public ulong? IndustryId { get; set; }
    public string? IndustryName { get; set; }
    public ulong? OwnerUserId { get; set; }
    public string? OwnerName { get; set; }
    public CrmCustomerRevenueSummaryDto RevenueSummary { get; set; } = new();
    public List<CrmCustomerProjectDto> Projects { get; set; } = [];
    public List<CrmCustomerSaasProductDto> SaasProducts { get; set; } = [];
    public List<CrmCustomerOpportunityDto> Opportunities { get; set; } = [];
    public List<CrmCustomerLeadDto> Leads { get; set; } = [];
}

public class CrmCustomerRevenueSummaryDto
{
    public decimal ProjectContractRevenue { get; set; }
    public decimal NonProjectWonValue { get; set; }
    public decimal TotalRevenue { get; set; }
    public decimal OpenPipelineValue { get; set; }
}

public class CrmCustomerProjectDto
{
    public ulong ProjectId { get; set; }
    public string Code { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;
    public string Status { get; set; } = string.Empty;
    public string ScheduleStatus { get; set; } = string.Empty;
    public decimal ProgressPercent { get; set; }
    public string RelationType { get; set; } = string.Empty;
    public decimal ContractRevenue { get; set; }
    public DateOnly StartDate { get; set; }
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
}

public class CrmCustomerLeadDto
{
    public ulong Id { get; set; }
    public string Code { get; set; } = string.Empty;
    public string CompanyName { get; set; } = string.Empty;
    public string Source { get; set; } = string.Empty;
    public string NeedDescription { get; set; } = string.Empty;
    public string Priority { get; set; } = string.Empty;
    public string Status { get; set; } = string.Empty;
    public DateTime? CreatedAt { get; set; }
}
