using Application.Common.Models;
using Application.Handlers.Projects.DTOs;
using MediatR;

namespace Application.Handlers.Projects.Queries.GetProjectContract;

public class GetProjectContractQuery : IRequest<AppResponse<ProjectContractResponse?>>
{
    public ulong ProjectId { get; set; }
}
