using Domain.Entities.Base;
using Domain.Entities.System;

namespace Domain.Entities.Business;

public class ProjectProgressHistory : BaseEntity
{
    public ulong ProjectId { get; set; }
    public DateOnly ReportDate { get; set; }
    public decimal? ProgressPercent { get; set; }
    public decimal? PlannedProgressPercent { get; set; }
    public string ScheduleStatus { get; set; } = string.Empty;
    public string Summary { get; set; } = string.Empty;
    public string? Blockers { get; set; }
    public ulong UpdatedByUserId { get; set; }
    public DateTime RecordedAt { get; set; }

    public Project Project { get; set; } = null!;
    public ApplicationUser UpdatedByUser { get; set; } = null!;
}
