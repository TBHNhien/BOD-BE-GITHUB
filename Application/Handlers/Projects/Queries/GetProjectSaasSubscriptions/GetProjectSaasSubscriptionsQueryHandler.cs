using System.Net;
using Application.Common.Constants;
using Application.Common.Models;
using Application.Handlers.Projects.DTOs;
using Application.Interfaces.Repositories.Business;
using MediatR;

namespace Application.Handlers.Projects.Queries.GetProjectSaasSubscriptions;

public class GetProjectSaasSubscriptionsQueryHandler(IProjectRepository projects)
    : IRequestHandler<GetProjectSaasSubscriptionsQuery, AppResponse<List<ProjectSaasSubscriptionResponse>>>
{
    public async Task<AppResponse<List<ProjectSaasSubscriptionResponse>>> Handle(
        GetProjectSaasSubscriptionsQuery request, CancellationToken cancellationToken)
    {
        var project = await projects.FirstOrDefaultAsync(
            predicate: p => p.Id == request.Id, asNoTracking: true, cancellationToken: cancellationToken);
        if (project == null)
            return AppResponse<List<ProjectSaasSubscriptionResponse>>.Fail(
                MessageConstants.Project.NotFound, statusCode: HttpStatusCode.NotFound);

        if (request.Available && project.CustomerPartnerId == null)
            return AppResponse<List<ProjectSaasSubscriptionResponse>>.Success([]);

        var subscriptions = await projects.GetProjectSaasSubscriptionsAsync(
            project.Id, request.Available ? project.CustomerPartnerId : null, cancellationToken);
        return AppResponse<List<ProjectSaasSubscriptionResponse>>.Success(subscriptions);
    }
}
