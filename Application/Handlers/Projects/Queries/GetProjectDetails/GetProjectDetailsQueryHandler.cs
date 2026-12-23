using Application.Common.Constants;
using Application.Common.Models;
using Application.Handlers.Projects.DTOs;
using Application.Handlers.Projects.Services;
using Application.Interfaces.Repositories.Business;
using Application.Interfaces.Services;
using MediatR;
namespace Application.Handlers.Projects.Queries.GetProjectDetails;

public class GetProjectDetailsQueryHandler(
    IProjectDossierRepository repository,
    IProjectRepository projects,
    IDateTimeService clock,
    ProjectSuggestedCostService suggestedCosts)
    : IRequestHandler<GetProjectDetailsQuery, AppResponse<ProjectDetailResponse>>
{
    public async Task<AppResponse<ProjectDetailResponse>> Handle(GetProjectDetailsQuery r, CancellationToken ct)
    {
        var p = await repository.LoadAsync(r.Id, false, ct);
        if (p == null)
            return AppResponse<ProjectDetailResponse>.Fail(
                MessageConstants.Project.NotFound, statusCode: System.Net.HttpStatusCode.NotFound);

        var today = DateOnly.FromDateTime(clock.SeaNow);
        var suggestedCost = await suggestedCosts.GetForProjectAsync(p, today, ct);
        var response = ProjectDetailResponse.From(p, today, suggestedCost);
        response.SaasSubscriptions = await projects.GetProjectSaasSubscriptionsAsync(p.Id, null, ct);
        return AppResponse<ProjectDetailResponse>.Success(response);
    }
}
