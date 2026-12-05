using Application.Common.Models;
using Application.Handlers.Projects.DTOs;
using MediatR;

namespace Application.Handlers.Projects.Queries.GetProjectDetails;

public class GetProjectDetailsQuery : IRequest<AppResponse<ProjectDetailResponse>>
{
    public ulong Id { get; set; }
}
