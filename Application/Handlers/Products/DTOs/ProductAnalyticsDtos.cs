namespace Application.Handlers.Products.DTOs;

public record ProductAnalyticsPeriodDto(
    string PeriodType,
    DateOnly FromDate,
    DateOnly ToDate,
    DateOnly CompareFromDate,
    DateOnly CompareToDate,
    string DisplayText);

public record ProductAnalyticsSummaryDto(
    int TotalProducts,
    int ActiveProducts,
    int ProductsWithProjects,
    int TotalLinkedProjects,
    decimal? TotalContractRevenue,
    decimal? RevenueGrowthPercent);

public class ProductChartItemDto
{
    public ulong Id { get; set; }
    public string Code { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;
    public string? Description { get; set; }
    public string Status { get; set; } = string.Empty;
    public string? PricingModel { get; set; }
    public string? DemoUrl { get; set; }
    public ulong? OwnerUserId { get; set; }
    public string? OwnerName { get; set; }
    public DateTime? CreatedAt { get; set; }
    public DateTime? LastModifiedAt { get; set; }
    public List<ProductIndustryResponse> Industries { get; set; } = [];
    public int PartnerCount { get; set; }
    public List<ProductPartnerResponse> Partners { get; set; } = [];

    public string ContractCurrency { get; set; } = "VND";
    // Business & project metrics
    public int TotalLinkedProjects { get; set; }
    public int PeriodLinkedProjects { get; set; }
    public decimal? ContractRevenue { get; set; }
    public decimal? TotalContractRevenueAllTime { get; set; }
    public decimal? RevenueGrowthPercent { get; set; }
}

public record ProductStatusChartDto(
    string Status,
    int ProductCount);

public record ProductIndustryChartDto(
    ulong? IndustryId,
    string IndustryCode,
    string IndustryName,
    int ProductCount,
    decimal? ContractRevenue);

public record ProductAnalyticsResponse(
    ProductAnalyticsPeriodDto PeriodInfo,
    ProductAnalyticsSummaryDto Summary,
    List<ProductChartItemDto> Products,
    List<ProductStatusChartDto> StatusBreakdown,
    List<ProductIndustryChartDto> IndustryBreakdown);
