using System.Text.Json.Serialization;

namespace Application.Handlers.Projects.DTOs;

public class ProjectDashboardResponse
{
    public ProjectDashboardPeriodInfoDto PeriodInfo { get; set; } = new();
    public string IndustryChartType { get; set; } = "BAR";
    public string MetadataScope { get; set; } = "CURRENT";
    public ProjectDashboardSummaryDto Summary { get; set; } = new();
    public List<ProjectIndustryBreakdownItemDto> IndustryBreakdown { get; set; } = [];
    public List<ProjectCustomerBreakdownItemDto> CustomerBreakdown { get; set; } = [];
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public List<ProjectProvinceRevenueDto>? ProvinceRevenueBreakdown { get; set; }
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public ProjectProvinceBreakdownTotalsDto? ProvinceBreakdownTotals { get; set; }
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public List<ProjectIndustryRevenueDto>? IndustryRevenueBreakdown { get; set; }
    public ProjectOverallProgressDto OverallProgress { get; set; } = new();
    public ProjectPortfolioFinancialOverviewDto FinancialOverview { get; set; } = new();
    public List<ProjectFinancialTrendPointDto> FinancialTrend { get; set; } = [];
    public ProjectScheduleHealthDto ScheduleHealth { get; set; } = new();
    public ProjectDashboardFeaturedSectionDto FeaturedProjects { get; set; } = new();
}

public class ProjectDashboardPeriodInfoDto
{
    public string PeriodType { get; set; } = string.Empty;
    public DateOnly? FromDate { get; set; }
    public DateOnly? ToDate { get; set; }
    public string DisplayText { get; set; } = string.Empty;
}

public class ProjectDashboardSummaryDto
{
    public int TotalProjects { get; set; }
    public int InProgressProjects { get; set; }
    public int CompletedProjects { get; set; }
    public int DelayedProjects { get; set; }
    public int PlannedProjects { get; set; }
    public int OnHoldProjects { get; set; }
    public int CancelledProjects { get; set; }
    public decimal? AverageProfitMarginPercent { get; set; }
}

public class ProjectIndustryBreakdownItemDto
{
    public ulong? IndustryId { get; set; }
    public string Code { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;
    public int ProjectCount { get; set; }
    public decimal Percentage { get; set; }
}

/// <summary>Số dự án theo khách hàng chính. <c>CustomerPartnerId</c> null = dự án chưa gán khách hàng.</summary>
public class ProjectCustomerBreakdownItemDto
{
    public ulong? CustomerPartnerId { get; set; }
    public string Name { get; set; } = string.Empty;
    public int ProjectCount { get; set; }
    public decimal Percentage { get; set; }
}

public record ProjectProvinceRevenueDto(ulong ProvinceId, string ProvinceName, int ProjectCount,
    decimal ProjectPercentage, decimal? Revenue, decimal? Percentage, List<ProjectProvinceCurrencyRevenueDto> ByCurrency);

public record ProjectProvinceCurrencyRevenueDto(string Currency, decimal? Revenue, decimal? Percentage);

public record ProjectProvinceBreakdownTotalsDto(int ProjectCount, List<ProjectProvinceCurrencyTotalDto> ByCurrency);

public record ProjectProvinceCurrencyTotalDto(string Currency, decimal? Revenue);

public record ProjectIndustryRevenueDto(ulong? IndustryId, string Code, string Name, int ProjectCount,
    decimal? Revenue, decimal? Percentage, List<ProjectProvinceCurrencyRevenueDto> ByCurrency);

public class ProjectOverallProgressDto
{
    public decimal? AverageActualProgressPercent { get; set; }
    public decimal? AveragePlannedProgressPercent { get; set; }
    public decimal? VariancePercent { get; set; }
    public int ReportedProjectCount { get; set; }
    public int TotalProjectCount { get; set; }
    public List<ProjectProgressTrendPointDto> MonthlyPoints { get; set; } = [];
}

public class ProjectProgressTrendPointDto
{
    public string Label { get; set; } = string.Empty;
    public int Year { get; set; }
    public int Month { get; set; }
    public decimal? PlannedPercent { get; set; }
    public decimal? ActualPercent { get; set; }
}

public class ProjectPortfolioFinancialOverviewDto
{
    public int LegacyFinancePhaseCount { get; set; }
    public string RevenueBasis => LegacyFinancePhaseCount > 0 ? "NET_RECEIPT_WITH_LEGACY_REVENUE" : "NET_RECEIPT";
    public string CostSource => "PROJECT_COST_BREAKDOWN";
    public bool HasMonthlyCostSource => false;
    public int UnassignedPhaseCount { get; set; }
    public bool IsComplete { get; set; }
    public int MissingFinancialDataCount { get; set; }
    public List<ProjectPortfolioFinancialOverviewDto> ByCurrency { get; set; } = [];
    public decimal? TotalContractValue { get; set; }
    public decimal? TotalRecognizedRevenue { get; set; }
    public decimal? TotalCost { get; set; }
    public decimal? TotalBudgetCost { get; set; }
    public decimal? GrossProfit { get; set; }
    public int MarginProjectCount { get; set; }
    public int MissingMarginProjectCount { get; set; }
    public decimal? GrossMarginPercent { get; set; }
    public string Currency { get; set; } = "VND";
}

public class ProjectFinancialTrendPointDto
{
    public bool IsCumulative { get; set; } = false;
    public string Label { get; set; } = string.Empty;
    public int Year { get; set; }
    public int Month { get; set; }
    public DateOnly? AsOfDate { get; set; }
    public decimal? Revenue { get; set; }
    public decimal? Cost { get; set; }
    public decimal? Profit { get; set; }
}

public class ProjectScheduleHealthDto
{
    public int TotalProjects { get; set; }
    public int OnTrackCount { get; set; }
    public decimal OnTrackPercent { get; set; }
    public int AtRiskCount { get; set; }
    public decimal AtRiskPercent { get; set; }
    public int DelayedCount { get; set; }
    public decimal DelayedPercent { get; set; }
    public int NotAssessedCount { get; set; }
    public decimal NotAssessedPercent { get; set; }
    public List<ProjectScheduleHealthItemDto> Items { get; set; } = [];
}

public class ProjectScheduleHealthItemDto
{
    public string ScheduleStatus { get; set; } = string.Empty;
    public int Count { get; set; }
    public decimal Percentage { get; set; }
}

public class ProjectDashboardFeaturedSectionDto
{
    public string ActiveTab { get; set; } = "ALL";
    public int AllCount { get; set; }
    public int InProgressCount { get; set; }
    public int CompletedCount { get; set; }
    public int DelayedCount { get; set; }
    public List<ProjectDashboardFeaturedItemDto> Items { get; set; } = [];
}

public class ProjectDashboardFeaturedItemDto
{
    public ulong Id { get; set; }
    public string Code { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;
    public string Status { get; set; } = string.Empty;
    public string ScheduleStatus { get; set; } = string.Empty;
    public ulong? CustomerPartnerId { get; set; }
    public string? CustomerName { get; set; }
    public ulong? LogoFileId { get; set; }
    public ulong? CustomerLogoFileId { get; set; }
    public ulong? ManagerUserId { get; set; }
    public string? ManagerName { get; set; }
    public List<ProjectIndustryResponse> Industries { get; set; } = [];
    public DateOnly? StartDate { get; set; }
    public DateOnly? PlannedEndDate { get; set; }
    public DateOnly? ActualEndDate { get; set; }
    public decimal? ProgressPercent { get; set; }
    public decimal? ContractValue { get; set; }
    public decimal? RecognizedRevenue { get; set; }
    public decimal? TotalCost { get; set; }
    public decimal? Profit { get; set; }
    public decimal? ProfitMarginPercent { get; set; }
    public string Currency { get; set; } = "VND";
}
