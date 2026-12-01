using System.Text.Json;
using System.Text.Json.Serialization;
using Application.Common.Models;
using Application.Handlers.Projects.DTOs;
using MediatR;

namespace Application.Handlers.Projects.Commands.CreateProject;

public class CreateProjectCommand : ProjectWriteRequest, IRequest<AppResponse<CreateProjectResponse>>
{
    [JsonExtensionData]
    public Dictionary<string, JsonElement>? AdditionalFields { get; set; }
}
public record CreateProjectResponse(ulong Id, string Code);
