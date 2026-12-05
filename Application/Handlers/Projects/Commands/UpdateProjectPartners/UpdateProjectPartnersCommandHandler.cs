using System.Net;
using Application.Common.Constants;
using Application.Common.Models;
using Application.Interfaces.Persistence;
using Application.Interfaces.Repositories.Business;
using MediatR;

namespace Application.Handlers.Projects.Commands.UpdateProjectPartners;

public class UpdateProjectPartnersCommandHandler(IProjectRepository projectRepository, IUnitOfWork unitOfWork)
    : IRequestHandler<UpdateProjectPartnersCommand, AppResponse>
{
    public Task<AppResponse> Handle(UpdateProjectPartnersCommand request, CancellationToken cancellationToken) =>
        unitOfWork.ExecuteInTransactionAsync(async ct =>
        {
            var project = await projectRepository.GetForUpdateAsync(request.Id, false, false, ct);
            if (project == null)
                return AppResponse.Fail(MessageConstants.Project.NotFound, statusCode: HttpStatusCode.NotFound);
            Application.Common.Helpers.ProjectRevisionGuard.Check(project, request.ExpectedProjectRevision);

            if (!await projectRepository.SyncPartnerLinksAsync(project.Id, request.Items!, ct))
                return AppResponse.Fail(MessageConstants.Project.PartnerNotFound);

            project.Revision++;
            return AppResponse.Success();
        }, cancellationToken: cancellationToken);
}
