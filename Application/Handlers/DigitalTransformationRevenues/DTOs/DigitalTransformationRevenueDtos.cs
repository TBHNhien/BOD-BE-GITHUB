namespace Application.Handlers.DigitalTransformationRevenues.DTOs;

public class DigitalTransformationProjectItemDto
{
    public ulong Id { get; set; }
    public string Code { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;
    public ulong ProvinceId { get; set; }
    public string ProvinceCode { get; set; } = string.Empty;
    public string ProvinceName { get; set; } = string.Empty;
    public ulong PartnerId { get; set; }
    public string PartnerCode { get; set; } = string.Empty;
    public string PartnerName { get; set; } = string.Empty;
    public string Status { get; set; } = string.Empty;
    public string ScheduleStatus { get; set; } = string.Empty;
    public decimal? ProgressPercent { get; set; }
    public string Currency { get; set; } = "VND";
    public decimal ContractValue { get; set; }
    public decimal Revenue { get; set; }
    public decimal CollectedAmount { get; set; }
    public decimal ActualCost { get; set; }
    public DateOnly? StartDate { get; set; }
    public DateOnly? PlannedEndDate { get; set; }
    public DateOnly? ActualEndDate { get; set; }
    public DateTime? CreatedAt { get; set; }
    public DateTime? UpdatedAt { get; set; }
}

public class DigitalTransformationRevenueSummaryResponse
{
    public DateOnly? From { get; set; }
    public DateOnly? To { get; set; }
    public DateOnly CutoffDate { get; set; }
    public decimal TotalRevenue { get; set; }
    public decimal TotalContractValue { get; set; }
    public decimal TotalCollectedAmount { get; set; }
    public decimal TotalActualCost { get; set; }
    public int ProvinceCount { get; set; }
    public int ProjectCount { get; set; }
    public List<DigitalTransformationProvinceSummaryDto> Provinces { get; set; } = [];
    public List<DigitalTransformationFinancialTrendPointDto> FinancialTrend { get; set; } = [];
}

public class DigitalTransformationFinancialTrendPointDto
{
    public string Label { get; set; } = string.Empty;
    public int Year { get; set; }
    public int Month { get; set; }
    public decimal? Revenue { get; set; }
    public decimal? Cost { get; set; }
    public decimal? Profit { get; set; }
}

public class DigitalTransformationProvinceSummaryDto
{
    public ulong ProvinceId { get; set; }
    public string ProvinceCode { get; set; } = string.Empty;
    public string ProvinceName { get; set; } = string.Empty;
    public ulong? PartnerId { get; set; }
    public string? PartnerCode { get; set; }
    public string? PartnerName { get; set; }
    public decimal Revenue { get; set; }
    public decimal ContractValue { get; set; }
    public decimal CollectedAmount { get; set; }
    public decimal ActualCost { get; set; }
    public decimal Percentage { get; set; }
    public int ProjectCount { get; set; }
    public List<DigitalTransformationProjectItemDto> Projects { get; set; } = [];
}

public class DigitalTransformationProvinceConfigItemDto
{
    public ulong ProvinceId { get; set; }
    public string ProvinceCode { get; set; } = string.Empty;
    public string ProvinceName { get; set; } = string.Empty;
    public string ProvinceType { get; set; } = string.Empty;
    public bool IsSelected { get; set; }
}
