using System.Text.Json.Serialization;
using Application.Common.Models;
using Application.Handlers.Projects.DTOs;
using MediatR;

namespace Application.Handlers.Projects.Commands.UpdateProject;

[System.Text.Json.Serialization.JsonUnmappedMemberHandling(System.Text.Json.Serialization.JsonUnmappedMemberHandling.Disallow)]
public class UpdateProjectCommand : ProjectWriteRequest, IRequest<AppResponse>
{
    [JsonIgnore]
    public ulong Id { get; set; }

    public string? Code
    {
        get;
        set
        {
            field = value?.Trim();
            CodeSpecified = true;
        }
    }

    [JsonIgnore]
    public bool CodeSpecified { get; private set; }
}
