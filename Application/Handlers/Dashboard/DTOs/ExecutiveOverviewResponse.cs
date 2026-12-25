using System.Text.Json.Serialization;

namespace Application.Handlers.Dashboard.DTOs;

public class ExecutiveOverviewResponse
{
    public DashboardPeriodInfoDto PeriodInfo { get; set; } = new();
    public FinancialPerformanceDto FinancialPerformance { get; set; } = new();
    public ProfitMarginDto ProfitMargin { get; set; } = new();
    public ExecutiveRevenueBySegmentDto RevenueBySegment { get; set; } = new();
    public ExecutiveFinancialEfficiencyDto FinancialEfficiency { get; set; } = new();
    public List<FinancialTrendPointDto> MonthlyTrend { get; set; } = [];
    public ProjectKpiDto ProjectsKpi { get; set; } = new();
    public SaasProductKpiDto SaasProductsKpi { get; set; } = new();
    public PartnerKpiDto PartnersKpi { get; set; } = new();
    public HrKpiDto HrKpi { get; set; } = new();
    /// <summary>Total expected value (VND) of every opportunity still open right now, regardless of the selected period.</summary>
    public decimal OpenOpportunityValue { get; set; }
}

public class DashboardPeriodInfoDto
{
    public string FinancialBasis { get; set; } = "CUMULATIVE_AS_OF_PERIOD_END";
    public string PeriodType { get; set; } = string.Empty;
    public DateOnly FromDate { get; set; }
    public DateOnly ToDate { get; set; }
    public DateOnly CompareFromDate { get; set; }
    public DateOnly CompareToDate { get; set; }
    public string DisplayText { get; set; } = string.Empty;
}

public class FinancialPerformanceDto
{
    public bool IsComplete { get; set; }
    public int MissingFinancialDataCount { get; set; }
    public decimal? Revenue { get; set; }
    public decimal? RevenueGrowthPercent { get; set; }
    public decimal? Cost { get; set; }
    public decimal? CostRatioPercent { get; set; }
    [JsonPropertyName("pnl")]
    public decimal? PnL { get; set; }
    public decimal? PnlGrowthPercent { get; set; }
    public string Currency { get; set; } = "VND";
}

public class ProfitMarginDto
{
    public decimal? NetMarginPercent { get; set; }
    public decimal? AnnualTargetMarginPercent { get; set; } = 32.0m;
    public decimal? ExceedTargetPoints { get; set; }
    public decimal? GrossProfit { get; set; }
    public decimal? OperatingCost { get; set; }
    public decimal? NetProfit { get; set; }
    public string Currency { get; set; } = "VND";
}

/// <summary>Actual revenue breakdown across 5 segments: Project, SaaS, Digital Transformation, Training, and Other.</summary>
public class ExecutiveRevenueBySegmentDto
{
    public decimal TotalRevenue { get; set; }
    public string Currency { get; set; } = "VND";
    public List<ExecutiveRevenueSegmentItemDto> Items { get; set; } = [];
}

public class ExecutiveRevenueSegmentItemDto
{
    /// <summary>PROJECT | SAAS | DIGITAL_TRANSFORMATION | TRAINING | OTHER</summary>
    public string Key { get; set; } = string.Empty;
    public decimal Revenue { get; set; }
    public decimal Percentage { get; set; }
}

/// <summary>
/// Period-filtered financial efficiency summary (Chart 3 — Hiệu Quả Tài Chính):
/// revenue matches <see cref="ExecutiveRevenueBySegmentDto.TotalRevenue"/>, cost matches company expenses + commissions
/// for the filtered period, tax = max(0, (revenue - cost) * 20%) computed on the full period, and netProfit = revenue - cost - tax.
/// </summary>
public class ExecutiveFinancialEfficiencyDto
{
    public decimal Revenue { get; set; }
    public decimal Cost { get; set; }
    public decimal ProfitBeforeTax { get; set; }
    public decimal TaxRatePercent { get; set; } = 20.0m;
    public decimal TaxAmount { get; set; }
    public decimal NetProfit { get; set; }
    public bool IsProfit { get; set; }
    public decimal RevenuePercent { get; set; }
    public decimal CostPercent { get; set; }
    public decimal TaxPercent { get; set; }
    public decimal? NetProfitPercent { get; set; }
    public decimal? OpportunityTotal { get; set; }
    public string Currency { get; set; } = "VND";
}

public class FinancialTrendPointDto
{
    public bool IsCumulative { get; set; } = false;
    public string Label { get; set; } = string.Empty; // e.g. "T1", "T2", ...
    public decimal? Revenue { get; set; }
    public decimal? Cost { get; set; }
    [JsonPropertyName("pnl")]
    public decimal? PnL { get; set; }
}

public class ProjectKpiDto
{
    public int ActiveCount { get; set; }
    public int OnScheduleCount { get; set; }
    public int AddedComparedToLastPeriod { get; set; }
}

public class SaasProductKpiDto
{
    public int TotalCount { get; set; }
    public int RevenueGeneratingCount { get; set; }
    public decimal? GrowthPercent { get; set; }
}

public class PartnerKpiDto
{
    public int TotalCount { get; set; }
    public int NewInPeriodCount { get; set; }
    public int AddedComparedToLastPeriod { get; set; }
}

public class HrKpiDto
{
    public int TotalActiveEmployees { get; set; }
    public int NewHiresInPeriod { get; set; }
    public int ResignationsInPeriod { get; set; }
    public DateTime? LastSyncedAt { get; set; }
}
