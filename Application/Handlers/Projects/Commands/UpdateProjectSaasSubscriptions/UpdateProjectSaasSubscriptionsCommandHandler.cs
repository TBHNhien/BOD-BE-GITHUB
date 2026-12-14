using System.Net;
using Application.Common.Constants;
using Application.Common.Helpers;
using Application.Common.Models;
using Application.Handlers.Projects.DTOs;
using Application.Interfaces.Persistence;
using Application.Interfaces.Repositories.Business;
using MediatR;

namespace Application.Handlers.Projects.Commands.UpdateProjectSaasSubscriptions;

public class UpdateProjectSaasSubscriptionsCommandHandler(
    IProjectRepository projects, ISaasSubscriptionRepository subscriptions, IUnitOfWork unitOfWork)
    : IRequestHandler<UpdateProjectSaasSubscriptionsCommand, AppResponse<ProjectDossierMutationResponse>>
{
    public Task<AppResponse<ProjectDossierMutationResponse>> Handle(
        UpdateProjectSaasSubscriptionsCommand request, CancellationToken cancellationToken) =>
        unitOfWork.ExecuteInTransactionAsync(async ct =>
        {
            var project = await projects.GetForUpdateAsync(request.Id, false, false, ct);
            if (project == null)
                return AppResponse<ProjectDossierMutationResponse>.Fail(
                    MessageConstants.Project.NotFound, statusCode: HttpStatusCode.NotFound);

            ProjectRevisionGuard.Check(project, request.ExpectedProjectRevision!.Value);
            var ids = request.SubscriptionIds!;
            if (ids.Length > 0 && project.CustomerPartnerId == null)
                return AppResponse<ProjectDossierMutationResponse>.Fail(MessageConstants.Project.CustomerRequired);

            var rows = await subscriptions.GetProjectLinksForUpdateAsync(project.Id, ids, ct);
            var wanted = ids.ToHashSet();
            var requested = rows.Where(s => wanted.Contains(s.Id)).ToList();

            if (requested.Count != wanted.Count)
                return AppResponse<ProjectDossierMutationResponse>.Fail(
                    MessageConstants.Project.SaasSubscriptionNotFound, statusCode: HttpStatusCode.NotFound);
            if (requested.Any(s => s.PartnerId != project.CustomerPartnerId))
                return AppResponse<ProjectDossierMutationResponse>.Fail(MessageConstants.Project.SaasSubscriptionCustomerMismatch);
            if (requested.Any(s => s.ProjectId.HasValue && s.ProjectId != project.Id))
                return AppResponse<ProjectDossierMutationResponse>.Fail(
                    MessageConstants.Project.SaasSubscriptionAssignedElsewhere, statusCode: HttpStatusCode.Conflict);

            var toAttach = requested.Where(s => s.ProjectId == null).ToList();
            var toDetach = rows.Where(s => s.ProjectId == project.Id && !wanted.Contains(s.Id)).ToList();
            foreach (var subscription in toAttach)
                subscription.ProjectId = project.Id;
            foreach (var subscription in toDetach)
                subscription.ProjectId = null;

            if (toAttach.Count != 0 || toDetach.Count != 0)
                project.Revision++;

            return AppResponse<ProjectDossierMutationResponse>.Success(new(project.Id, project.Revision, "SAVED", null));
        }, cancellationToken: cancellationToken);
}
