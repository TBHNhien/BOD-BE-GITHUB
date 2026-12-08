namespace Application.Handlers.Dashboard.DTOs;

public class ExecutiveCustomerSegmentsResponse
{
    public DashboardPeriodInfoDto? PeriodInfo { get; set; }
    public int TotalCount { get; set; }
    public List<ExecutiveCustomerSegmentItemDto> Segments { get; set; } = [];
    public List<ExecutiveCustomerSegmentMonthlyPointDto> MonthlyTrend { get; set; } = [];
}

public class ExecutiveCustomerSegmentItemDto
{
    public string Segment { get; set; } = string.Empty;
    public string Label { get; set; } = string.Empty;
    public int Count { get; set; }
    public decimal Percentage { get; set; }
    public string Unit { get; set; } = string.Empty;
}

public class ExecutiveCustomerSegmentMonthlyPointDto
{
    public int Month { get; set; }
    public string Label { get; set; } = string.Empty;
    public int ProjectCount { get; set; }
    public int SaasCount { get; set; }
    public int DigitalTransformationCount { get; set; }
}
