namespace Application.Handlers.Projects.DTOs;

public record ProjectProgressReportResponse(
    ulong Id,
    ulong ProjectId,
    decimal ProgressPercent,
    string ScheduleStatus,
    string Summary,
    string? Blockers,
    ulong UpdatedByUserId,
    string? UpdatedByName,
    DateTime RecordedAt);
