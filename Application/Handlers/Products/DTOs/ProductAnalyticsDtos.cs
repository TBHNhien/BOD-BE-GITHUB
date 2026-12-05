namespace Application.Handlers.Products.DTOs;

public record CurrencyAmountDto(string Currency, decimal Amount);

public record CurrencyComparisonDto(
    string Currency,
    decimal CurrentAmount,
    decimal CompareAmount,
    decimal GrowthPercent);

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
    int AiEnabledProducts,
    int ProductsWithProjects,
    int TotalLinkedProjects,
    decimal? TotalContractRevenue,
    decimal? RevenueGrowthPercent,
    int TotalAiModels,
    int ActiveAiModels,
    long TotalAiRequests,
    long TotalAiErrors,
    decimal? AiSuccessRatePercent,
    long TotalInputTokens,
    long TotalCachedInputTokens,
    long TotalOutputTokens,
    long TotalAiTokens,
    decimal TokenGrowthPercent,
    decimal TotalAiCostUsd,
    decimal TotalAiCostVnd,
    List<CurrencyComparisonDto> AiCostsByCurrency);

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

    // AI metrics (within selected period)
    public int AiModelCount { get; set; }
    public int ActiveAiModelCount { get; set; }
    public List<string> AiProviders { get; set; } = [];
    public long AiRequests { get; set; }
    public long AiErrors { get; set; }
    public decimal? AiSuccessRatePercent { get; set; }
    public long InputTokens { get; set; }
    public long CachedInputTokens { get; set; }
    public long OutputTokens { get; set; }
    public long TotalTokens { get; set; }
    public decimal TokenSharePercent { get; set; }
    public decimal AiCostUsd { get; set; }
    public decimal AiCostVnd { get; set; }
    public List<CurrencyAmountDto> AiCostsByCurrency { get; set; } = [];
}

public record ProductAiTrendSeriesItemDto(
    ulong ProductId,
    string ProductCode,
    string ProductName,
    long RequestCount,
    long TotalTokens,
    decimal CostUsd,
    decimal CostVnd);

public record ProductAiTrendBucketDto(
    string Label,
    DateOnly FromDate,
    DateOnly ToDate,
    long TotalRequests,
    long TotalInputTokens,
    long TotalCachedInputTokens,
    long TotalOutputTokens,
    long TotalTokens,
    decimal TotalCostUsd,
    decimal TotalCostVnd,
    List<ProductAiTrendSeriesItemDto> ByProduct);

public record ProductStatusChartDto(
    string Status,
    int ProductCount,
    int AiEnabledProductCount,
    long TotalAiTokens);

public record ProductIndustryChartDto(
    ulong? IndustryId,
    string IndustryCode,
    string IndustryName,
    int ProductCount,
    int AiEnabledProductCount,
    decimal? ContractRevenue,
    long TotalAiTokens,
    decimal AiCostUsd,
    decimal AiCostVnd);

public record ProductAiProviderModelChartDto(
    string Provider,
    string ModelName,
    int ProductCount,
    List<string> ProductNames,
    long RequestCount,
    long InputTokens,
    long CachedInputTokens,
    long OutputTokens,
    long TotalTokens,
    decimal TokenSharePercent,
    decimal CostUsd,
    decimal CostVnd,
    List<CurrencyAmountDto> CostsByCurrency);

public record ProductTopAiTaskChartDto(
    ulong ProductId,
    string ProductCode,
    string ProductName,
    ulong ProductAiModelId,
    string AiModelDisplayName,
    string Provider,
    string ModelName,
    string TaskName,
    long RequestCount,
    long ErrorCount,
    long TotalTokens,
    decimal Cost,
    string Currency);

public record ProductAnalyticsResponse(
    ProductAnalyticsPeriodDto PeriodInfo,
    ProductAnalyticsSummaryDto Summary,
    List<ProductChartItemDto> Products,
    List<ProductAiTrendBucketDto> ProductAiTrend,
    List<ProductStatusChartDto> StatusBreakdown,
    List<ProductIndustryChartDto> IndustryBreakdown,
    List<ProductAiProviderModelChartDto> AiModelBreakdown,
    List<ProductTopAiTaskChartDto> TopAiTasks);
