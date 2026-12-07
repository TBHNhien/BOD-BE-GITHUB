using Application.Common.Models;
using Application.Handlers.Projects.DTOs;
using MediatR;
namespace Application.Handlers.Projects.Commands.CreateProject;

[System.Text.Json.Serialization.JsonUnmappedMemberHandling(System.Text.Json.Serialization.JsonUnmappedMemberHandling.Disallow)]
public class CreateProjectCommand : ProjectWriteRequest, IRequest<AppResponse<CreateProjectResponse>>
{
    public string Code { get; set => field = value?.Trim() ?? string.Empty; } = string.Empty;
}
public record CreateProjectResponse(ulong Id, string Code, long ProjectRevision = 0);
