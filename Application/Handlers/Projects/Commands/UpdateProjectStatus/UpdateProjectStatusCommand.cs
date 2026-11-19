using System.Text.Json.Serialization;
using Application.Common.Models;
using MediatR;

namespace Application.Handlers.Projects.Commands.UpdateProjectStatus;

public class UpdateProjectStatusCommand : IRequest<AppResponse>
{
    [JsonIgnore]
    public ulong Id { get; set; }
    public string Status { get; set => field = value?.Trim() ?? string.Empty; } = string.Empty;
}
