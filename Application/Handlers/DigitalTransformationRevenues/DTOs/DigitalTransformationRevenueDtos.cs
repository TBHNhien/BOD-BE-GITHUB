namespace Application.Handlers.DigitalTransformationRevenues.DTOs;

public class DigitalTransformationRevenueResponse
{
    public ulong Id { get; set; }
    public ulong ProvinceId { get; set; }
    public string ProvinceCode { get; set; } = string.Empty;
    public string ProvinceName { get; set; } = string.Empty;
    public DateOnly PeriodStart { get; set; }
    public decimal Revenue { get; set; }
    public string? Notes { get; set; }
    public DateTime? CreatedAt { get; set; }
    public DateTime? UpdatedAt { get; set; }
}

public class DigitalTransformationRevenueCreatedResponse
{
    public ulong Id { get; set; }
}

public class DigitalTransformationRevenueBatchResultDto
{
    public int CreatedCount { get; set; }
    public int UpdatedCount { get; set; }
    public int DeletedCount { get; set; }
}

public class DigitalTransformationRevenueSummaryResponse
{
    public DateOnly? From { get; set; }
    public DateOnly? To { get; set; }
    public decimal TotalRevenue { get; set; }
    public int ProvinceCount { get; set; }
    public List<DigitalTransformationProvinceSummaryDto> Provinces { get; set; } = [];
}

public class DigitalTransformationProvinceSummaryDto
{
    public ulong ProvinceId { get; set; }
    public string ProvinceCode { get; set; } = string.Empty;
    public string ProvinceName { get; set; } = string.Empty;
    public decimal Revenue { get; set; }
    public decimal Percentage { get; set; }
    public int MonthCount { get; set; }
}
