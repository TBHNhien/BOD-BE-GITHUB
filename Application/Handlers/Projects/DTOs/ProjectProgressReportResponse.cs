using Domain.Entities.Business;
namespace Application.Handlers.Projects.DTOs;

public record ProjectProgressReportResponse(ulong Id, ulong ProjectId, decimal? ProgressPercent, string ScheduleStatus,
    string Summary, string? Blockers, ulong UpdatedByUserId, string? UpdatedByName, DateTime RecordedAt)
{
    public DateOnly ReportDate { get; init; }
    public decimal? PlannedProgressPercent { get; init; }
    public long ProjectRevision { get; init; }
    public static ProjectProgressReportResponse From(ProjectProgressHistory x) => new(x.Id, x.ProjectId, x.ProgressPercent,
        x.ScheduleStatus, x.Summary, x.Blockers, x.UpdatedByUserId, null, x.RecordedAt)
    { ReportDate = x.ReportDate, PlannedProgressPercent = x.PlannedProgressPercent };
}
