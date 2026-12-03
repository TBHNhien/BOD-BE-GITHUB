using System.Text.Json.Serialization;
using Application.Common.Models;
using Application.Handlers.Projects.DTOs;
using MediatR;

namespace Application.Handlers.Projects.Commands.CreateProjectProgressReport;

public class CreateProjectProgressReportCommand : IRequest<AppResponse<ProjectProgressReportResponse>>
{
    public long ExpectedProjectRevision { get; set; }
    [JsonIgnore]
    public ulong Id { get; set; }
    public decimal? ProgressPercent { get; set; }
    public string ScheduleStatus { get; set => field = value?.Trim() ?? string.Empty; } = string.Empty;
    public string Summary { get; set => field = value?.Trim() ?? string.Empty; } = string.Empty;
    public string? Blockers { get; set => field = string.IsNullOrWhiteSpace(value) ? null : value.Trim(); }
}
