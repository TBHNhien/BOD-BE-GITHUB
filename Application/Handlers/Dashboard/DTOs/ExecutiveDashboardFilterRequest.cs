using Domain.Enums;

namespace Application.Handlers.Dashboard.DTOs;

public class ExecutiveDashboardFilterRequest
{
    public DashboardPeriodType? PeriodType { get; set; }
    public DateOnly? FromDate { get; set; }
    public DateOnly? ToDate { get; set; }
    public int? Year { get; set; }
    public int? Quarter { get; set; }
    public int? Month { get; set; }
    public DateOnly? SpecificDay { get; set; }

    /// <summary>
    /// Which period the growth figures compare against for a month or a quarter.
    /// Omitted keeps the original behaviour: the same period one year earlier.
    /// </summary>
    public DashboardCompareMode? CompareMode { get; set; }
    public string? Currency { get; set => field = value?.Trim().ToUpperInvariant(); }
}
