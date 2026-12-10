using System.Net;
using Application.Common.Constants;
using Application.Common.Models;
using Application.Interfaces.Persistence;
using Application.Interfaces.Repositories.Business;
using MediatR;

namespace Application.Handlers.Projects.Commands.DeleteProject;

public class DeleteProjectCommandHandler(
    IProjectRepository projectRepository, ISaasSubscriptionRepository subscriptions, IUnitOfWork unitOfWork)
    : IRequestHandler<DeleteProjectCommand, AppResponse>
{
    public Task<AppResponse> Handle(DeleteProjectCommand request, CancellationToken cancellationToken)
    {
        return unitOfWork.ExecuteInTransactionAsync(async ct =>
        {
            var project = await projectRepository.GetForUpdateAsync(request.Id, false, false, ct);
            if (project == null)
                return AppResponse.Fail(MessageConstants.Project.NotFound, statusCode: HttpStatusCode.NotFound);

            var linkedSubscriptions = await subscriptions.GetProjectLinksForUpdateAsync(project.Id, [], ct);
            foreach (var subscription in linkedSubscriptions)
                subscription.ProjectId = null;

            projectRepository.Remove(project);
            project.Revision++;
            return AppResponse.Success();
        }, cancellationToken: cancellationToken);
    }
}
