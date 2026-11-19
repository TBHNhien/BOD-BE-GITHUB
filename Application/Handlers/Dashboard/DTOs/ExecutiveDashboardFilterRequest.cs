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
}
