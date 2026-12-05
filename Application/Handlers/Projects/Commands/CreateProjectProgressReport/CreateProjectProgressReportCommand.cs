using System.Text.Json.Serialization;
using Application.Common.Models;
using Application.Handlers.Projects.DTOs;
using MediatR;
namespace Application.Handlers.Projects.Commands.CreateProjectProgressReport;

public class CreateProjectProgressReportCommand : ProjectProgressInput, IRequest<AppResponse<ProjectProgressReportResponse>>
{
    [JsonIgnore] public ulong Id { get; set; }
    public long ExpectedProjectRevision { get; set; }
}
