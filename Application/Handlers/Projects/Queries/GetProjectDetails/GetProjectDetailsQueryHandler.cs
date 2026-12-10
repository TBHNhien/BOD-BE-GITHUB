using Application.Common.Constants;
using Application.Common.Models;
using Application.Handlers.Projects.DTOs;
using Application.Interfaces.Repositories.Business;
using Application.Interfaces.Services;
using MediatR;
namespace Application.Handlers.Projects.Queries.GetProjectDetails;

public class GetProjectDetailsQueryHandler(
    IProjectDossierRepository repository, IProjectRepository projects, IDateTimeService clock)
    : IRequestHandler<GetProjectDetailsQuery, AppResponse<ProjectDetailResponse>>
{
    public async Task<AppResponse<ProjectDetailResponse>> Handle(GetProjectDetailsQuery r, CancellationToken ct)
    {
        var p = await repository.LoadAsync(r.Id, false, ct);
        if (p == null)
            return AppResponse<ProjectDetailResponse>.Fail(
                MessageConstants.Project.NotFound, statusCode: System.Net.HttpStatusCode.NotFound);

        var response = ProjectDetailResponse.From(p, DateOnly.FromDateTime(clock.SeaNow));
        response.SaasSubscriptions = await projects.GetProjectSaasSubscriptionsAsync(p.Id, null, ct);
        return AppResponse<ProjectDetailResponse>.Success(response);
    }
}
