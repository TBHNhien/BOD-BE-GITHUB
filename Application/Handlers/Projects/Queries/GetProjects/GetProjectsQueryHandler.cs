using Application.Common.Models;
using Application.Handlers.Projects.DTOs;
using Application.Handlers.Projects.Services;
using Application.Interfaces.Paginate;
using Application.Interfaces.Repositories.Business;
using MediatR;
namespace Application.Handlers.Projects.Queries.GetProjects;

public class GetProjectsQueryHandler(IProjectRepository repository, ProjectSuggestedCostService suggestedCosts)
    : IRequestHandler<GetProjectsQuery, AppResponse<IPaginate<ProjectListItemResponse>>>
{
    public async Task<AppResponse<IPaginate<ProjectListItemResponse>>> Handle(GetProjectsQuery r, CancellationToken ct)
    {
        var suggestedContext = await suggestedCosts.LoadContextAsync(r.CutoffDate, ct);
        return AppResponse<IPaginate<ProjectListItemResponse>>.Success(await repository.GetProjectPageAsync(r, ct, suggestedContext));
    }
}
