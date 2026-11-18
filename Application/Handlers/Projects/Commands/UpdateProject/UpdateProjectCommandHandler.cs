using System.Net;
using Application.Common.Constants;
using Application.Common.Models;
using Application.Interfaces.Persistence;
using Application.Interfaces.Repositories.Business;
using Application.Interfaces.Repositories.System;
using Domain.Entities.Business;
using MediatR;

namespace Application.Handlers.Projects.Commands.UpdateProject;

public class UpdateProjectCommandHandler(
    IProjectRepository projectRepository,
    IUserRepository userRepository,
    IUnitOfWork unitOfWork) : IRequestHandler<UpdateProjectCommand, AppResponse>
{
    public Task<AppResponse> Handle(UpdateProjectCommand request, CancellationToken cancellationToken)
    {
        return unitOfWork.ExecuteInTransactionAsync(async ct =>
        {
            var project = await projectRepository.GetForUpdateAsync(
                request.Id, request.Configuration != null, request.IndustryIds != null, ct);
            if (project == null)
                return AppResponse.Fail(MessageConstants.Project.NotFound, statusCode: HttpStatusCode.NotFound);

            if (await projectRepository.CodeExistsAsync(request.Code, project.Id, ct))
                return AppResponse.Fail(MessageConstants.Project.AlreadyExists, statusCode: HttpStatusCode.Conflict);

            if (request.ManagerUserId is { } managerId && !await userRepository.AnyAsync(x => x.Id == managerId, ct))
                return AppResponse.Fail(MessageConstants.User.NotFound);

            if (request.IndustryIds is { Length: > 0 } ids &&
                await projectRepository.CountIndustriesAsync(ids, ct) != ids.Length)
                return AppResponse.Fail(MessageConstants.Project.IndustryNotFound);

            request.ApplyTo(project);
            if (request.Configuration != null)
            {
                project.Configuration ??= new ProjectConfiguration();
                request.Configuration.ApplyTo(project.Configuration);
            }

            if (request.IndustryIds != null)
            {
                var requestedIds = request.IndustryIds.ToHashSet();
                var currentIds = project.ProjectIndustries.Select(link => link.IndustryId).ToHashSet();
                projectRepository.RemoveIndustryLinks(
                    project.ProjectIndustries.Where(link => !requestedIds.Contains(link.IndustryId)).ToList());

                foreach (var id in requestedIds.Except(currentIds))
                    project.ProjectIndustries.Add(new ProjectIndustry { ProjectId = project.Id, IndustryId = id });
            }

            projectRepository.MarkUpdated(project);
            return AppResponse.Success();
        }, cancellationToken: cancellationToken);
    }
}
