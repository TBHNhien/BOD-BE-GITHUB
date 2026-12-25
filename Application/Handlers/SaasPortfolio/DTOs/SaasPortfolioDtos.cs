using Application.Handlers.Partners.DTOs;

namespace Application.Handlers.SaasPortfolio.DTOs;

public class SaasPortfolioResponse
{
    public int Year { get; set; }
    public string PeriodType { get; set; } = "Year";
    public int? Month { get; set; }
    public DateOnly From { get; set; }
    public DateOnly To { get; set; }
    public DateOnly CutoffDate { get; set; }
    public SaasPortfolioSummaryDto Summary { get; set; } = new();
    public List<SaasMonthlyTrendPointDto> MonthlyTrend { get; set; } = [];
    public SaasCustomerStatusDto CustomerStatus { get; set; } = new();
    public List<SaasPortfolioProductDto> Products { get; set; } = [];
}

public class SaasPortfolioSummaryDto
{
    public int TotalProducts { get; set; }
    public int? TotalCustomers { get; set; }
    public decimal? CustomerGrowthPercent { get; set; }
    public decimal? TotalRevenue { get; set; }
    public decimal? RevenueGrowthPercent { get; set; }
    public decimal? Mrr { get; set; }
    public decimal? MrrGrowthPercent { get; set; }
    public decimal? Arr { get; set; }
    public decimal? ArrGrowthPercent { get; set; }
    public SaasFinancialsDto Financials { get; set; } = new();
    public SaasFinancialsDto PeriodFinancials { get; set; } = new();
}

public class SaasMonthlyTrendPointDto
{
    public string Label { get; set; } = string.Empty;
    public int Year { get; set; }
    public int Month { get; set; }
    public decimal? Revenue { get; set; }
    public decimal? Cost { get; set; }
    public decimal? CollectedAmount { get; set; }
    public decimal? Profit { get; set; }
    public decimal? GrowthPercent { get; set; }
}

public class SaasCustomerStatusDto
{
    public int? Total { get; set; }
    public int? TotalActive { get; set; }
    public int? Active { get; set; }
    public int? NewCustomers { get; set; }
    public int? RenewalDue { get; set; }
    public int? Churned { get; set; }
}

public class SaasPortfolioProductDto
{
    public ulong Id { get; set; }
    public string Code { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;
    public string? Description { get; set; }
    public string? Group { get; set; }
    public string Status { get; set; } = string.Empty;
    public string? PricingModel { get; set; }
    public int? Customers { get; set; }
    public decimal? CustomerGrowthPercent { get; set; }
    public decimal? Revenue { get; set; }
    public decimal? RevenueGrowthPercent { get; set; }
    public decimal? Mrr { get; set; }
    public decimal? MrrGrowthPercent { get; set; }
    public decimal? Arr { get; set; }
    public decimal? ArrGrowthPercent { get; set; }
    public decimal? RevenueSharePercent { get; set; }
    public decimal? CustomerSharePercent { get; set; }
    public List<decimal?> MonthlyRevenue { get; set; } = [];
    public SaasFinancialsDto Financials { get; set; } = new();
    public SaasFinancialsDto PeriodFinancials { get; set; } = new();
}

public class SaasProductOverviewResponse
{
    public int Year { get; set; }
    public string PeriodType { get; set; } = "Year";
    public int? Month { get; set; }
    public DateOnly From { get; set; }
    public DateOnly To { get; set; }
    public DateOnly CutoffDate { get; set; }
    public SaasProductProfileDto Product { get; set; } = new();
    public SaasProductKpiDto Kpi { get; set; } = new();
    public SaasProductUsageDto Usage { get; set; } = new();
    public List<SaasMixItemDto> PackageMix { get; set; } = [];
    public List<SaasMixItemDto> IndustryMix { get; set; } = [];
    public List<SaasRoadmapItemDto> RoadmapItems { get; set; } = [];
    public SaasCustomerStatusDto CustomerStatus { get; set; } = new();
    public List<SaasCustomerCardDto> Customers { get; set; } = [];
    public SaasProductPnlDto Pnl { get; set; } = new();
    public SaasFinancialsDto Financials { get; set; } = new();
    public SaasFinancialsDto PeriodFinancials { get; set; } = new();
    public List<SaasMonthlyFinancePointDto> MonthlyFinance { get; set; } = [];
    public SaasProductContractsDto Contracts { get; set; } = new();
    public List<SaasProductDocumentCountDto> Documents { get; set; } = [];
}

public class SaasProductProfileDto
{
    public ulong Id { get; set; }
    public string Code { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;
    public string? Description { get; set; }
    public string? Group { get; set; }
    public string Status { get; set; } = string.Empty;
    public string? PricingModel { get; set; }
    public decimal? InitialCost { get; set; }
    public DateOnly? InitialCostDate { get; set; }
    public string? InitialCostNote { get; set; }
    public string? Version { get; set; }
    public DateOnly? VersionDate { get; set; }
    public string? RoadmapLabel { get; set; }
}

public class SaasProductKpiDto
{
    public int? Customers { get; set; }
    public decimal? CustomerGrowthPercent { get; set; }
    public int? NewCustomersYtd { get; set; }
    public decimal? NewCustomersGrowthPercent { get; set; }
    public int? RenewalDue { get; set; }
    public int? Churned { get; set; }
    public decimal? ChurnedDeltaPercent { get; set; }
    public decimal? Revenue { get; set; }
    public decimal? RevenueGrowthPercent { get; set; }
    public decimal? Mrr { get; set; }
    public decimal? MrrGrowthPercent { get; set; }
    public decimal? Arr { get; set; }
    public decimal? ArrGrowthPercent { get; set; }
    public decimal? MarginPercent { get; set; }
    public decimal? MarginDeltaPoints { get; set; }
}

public class SaasProductUsageDto
{
    public int? ActiveUsers { get; set; }
    public decimal? UptimePercent { get; set; }
    public decimal? AvgLatencyMs { get; set; }
    public decimal? NpsScore { get; set; }
}

public class SaasMixItemDto
{
    public string Label { get; set; } = string.Empty;
    public decimal Value { get; set; }
    public decimal? Amount { get; set; }
    public int? Count { get; set; }
}

public class SaasRoadmapItemDto
{
    public string Version { get; set; } = string.Empty;
    public DateOnly TargetDate { get; set; }
    public string Summary { get; set; } = string.Empty;
    public string Status { get; set; } = "PLANNED";
}

public class SaasCustomerCardDto
{
    public string Id { get; set; } = string.Empty;
    public string Company { get; set; } = string.Empty;
    public string? Segment { get; set; }
    public string GroupStatus { get; set; } = "ACTIVE";
    public string? PlanName { get; set; }
    public int? AccountCount { get; set; }
    public decimal? Mrr { get; set; }
    public decimal? Revenue { get; set; }
    public int? Projects { get; set; }
    public string? Products { get; set; }
    public DateOnly? Since { get; set; }
    public DateOnly? ExpiryDate { get; set; }
    public string? RepresentativeName { get; set; }
    public List<PartnerContactResponse> Contacts { get; set; } = [];
}

public class SaasProductPnlDto
{
    public decimal? Revenue { get; set; }
    public decimal? DirectCost { get; set; }
    public decimal? Opex { get; set; }
    public decimal? Profit { get; set; }
    public decimal? MarginPercent { get; set; }
    public decimal? DirectCostPercent { get; set; }
    public decimal? OpexPercent { get; set; }
}

public class SaasMonthlyFinancePointDto
{
    public string Label { get; set; } = string.Empty;
    public int Year { get; set; }
    public int Month { get; set; }
    public decimal? Revenue { get; set; }
    public decimal? Cost { get; set; }
    public decimal? Profit { get; set; }
    public decimal? CashIn { get; set; }
    public decimal? CashOut { get; set; }
}

public class SaasProductContractsDto
{
    public int? Total { get; set; }
    public int? Active { get; set; }
    public decimal? ActiveValue { get; set; }
    public decimal? RevenueYtd { get; set; }
}

public class SaasProductDocumentCountDto
{
    public string Kind { get; set; } = string.Empty;
    public string Label { get; set; } = string.Empty;
    public int Count { get; set; }
}

public class SaasFinancialsDto
{
    public DateOnly? From { get; set; }
    public DateOnly CutoffDate { get; set; }
    public string Currency { get; set; } = "VND";
    public string TaxBasis { get; set; } = "NET_EXCLUDING_TAX";

    public decimal? InitialCost { get; set; }
    public decimal? WonOpportunityCost { get; set; }
    /// <summary>One-off commission of the subscriptions that started in scope. A blank commission is not a missing cost.</summary>
    public decimal CommissionCost { get; set; }
    public decimal? TotalCost { get; set; }
    public decimal KnownCostSubtotal { get; set; }
    public bool IsCostComplete { get; set; }
    public int MissingCostCount { get; set; }

    public decimal ContractValue { get; set; }
    public decimal CollectedAmount { get; set; }
    public decimal OutstandingAmount { get; set; }
    public decimal ScheduledAmount { get; set; }
    public decimal UnscheduledAmount { get; set; }

    /// <summary>Lợi nhuận = CollectedAmount - TotalCost (null khi TotalCost chưa đủ nguồn nhập).</summary>
    public decimal? Profit { get; set; }
}
