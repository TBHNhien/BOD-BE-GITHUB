using Application.Common.Models;
using Application.Handlers.Projects.DTOs;
using Application.Interfaces.Paginate;
using Application.Interfaces.Repositories.Business;
using MediatR;
namespace Application.Handlers.Projects.Queries.GetProjects;

public class GetProjectsQueryHandler(IProjectRepository repository) : IRequestHandler<GetProjectsQuery, AppResponse<IPaginate<ProjectListItemResponse>>>
{
    public async Task<AppResponse<IPaginate<ProjectListItemResponse>>> Handle(GetProjectsQuery r, CancellationToken ct) =>
        AppResponse<IPaginate<ProjectListItemResponse>>.Success(await repository.GetProjectPageAsync(r, ct));
}
