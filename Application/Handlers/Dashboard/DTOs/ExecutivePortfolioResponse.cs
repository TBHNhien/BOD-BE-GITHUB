namespace Application.Handlers.Dashboard.DTOs;

public class ExecutivePortfolioResponse
{
    public DashboardPeriodInfoDto PeriodInfo { get; set; } = new();
    public ProjectPortfolioSummaryDto Summary { get; set; } = new();
    public List<ProjectPortfolioItemDto> Projects { get; set; } = [];
    public List<SaasProductItemDto> SaasProducts { get; set; } = [];
    public List<FeaturedPartnerDto> FeaturedPartners { get; set; } = [];
    public EcosystemCoverageDto EcosystemCoverage { get; set; } = new();
}

public class ProjectPortfolioSummaryDto
{
    public decimal? TotalPipelineRevenue { get; set; }
    public decimal? AcceptedRevenue { get; set; }
    public int AtRiskCount { get; set; }
    public int DelayedCount { get; set; }
    public int OnTrackCount { get; set; }
    public int NotAssessedCount { get; set; }
    public int HighRiskCount { get; set; }
    public int TotalProjectCount { get; set; }
    public string Currency { get; set; } = "VND";
    public List<ProjectPortfolioCurrencyDto> ByCurrency { get; set; } = [];
}

public class ProjectPortfolioCurrencyDto
{
    public string Currency { get; set; } = "VND";
    public decimal? ContractValue { get; set; }
    public decimal? AcceptedValue { get; set; }
    public int ProjectCount { get; set; }
}

public class ProjectPortfolioItemDto
{
    public ulong Id { get; set; }
    public string Code { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;
    public string IndustryName { get; set; } = string.Empty; // e.g. "Enterprise", "Product Lab"
    public decimal? ContractRevenue { get; set; }
    public string Currency { get; set; } = "VND";
    public decimal ProgressPercent { get; set; }
    public string ScheduleStatus { get; set; } = string.Empty; // e.g. "ON_TRACK", "AT_RISK", "DELAYED", "NOT_ASSESSED"
    public string Status { get; set; } = string.Empty; // e.g. "PLANNED", "IN_PROGRESS", "ON_HOLD", "ACCEPTED", "CANCELLED"
    public DateOnly StartDate { get; set; }
}

public class SaasProductItemDto
{
    public ulong Id { get; set; }
    public string Code { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;
    public decimal Arr { get; set; } // Annual Recurring Revenue (ARR)
    public decimal GrowthPercent { get; set; } // Growth percentage e.g. +22%, +18%
    public int CustomerCount { get; set; } // Customer count calculated in DTO
}

public class FeaturedPartnerDto
{
    public ulong Id { get; set; }
    public string Code { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;
    public string PartnerType { get; set; } = string.Empty; // e.g. "Strategic Partner", "Tech Infrastructure", "Ecosystem Member"
    public int LinkedProjectCount { get; set; }
}

public class EcosystemCoverageDto
{
    public int CoveredIndustries { get; set; }
    public int TotalIndustries { get; set; }
    public string RatioText { get; set; } = "7/10";
    public decimal CoveragePercent { get; set; } = 70.0m;
}
