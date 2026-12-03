using System.Net;
using Application.Common.Constants;
using Application.Common.Models;
using Application.Interfaces.Persistence;
using Application.Interfaces.Repositories.Business;
using Application.Interfaces.Repositories.System;
using Domain.Entities.Business;
using Domain.Enums;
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
            Application.Common.Helpers.ProjectRevisionGuard.Check(project, request.ExpectedProjectRevision);

            if (request.CustomerPartnerIdSpecified)
            {
                if (request.CustomerPartnerId == null && project.CustomerPartnerId != null)
                    return AppResponse.Fail(MessageConstants.Project.CustomerRequired);
                if (request.CustomerPartnerId is { } customerId &&
                    !await projectRepository.LockCustomerAsync(customerId, ct))
                    return AppResponse.Fail(MessageConstants.Project.CustomerInvalid);
                if (project.CustomerPartnerId != null && project.CustomerPartnerId != request.CustomerPartnerId &&
                    await projectRepository.AnyAsync(p => p.Id == project.Id &&
                        ((p.Contract != null && p.Contract.Status != ProjectContractStatus.DRAFT) ||
                         p.Finances.Any() || p.Phases.Any(phase => phase.Finances.Any())), ct))
                    return AppResponse.Fail(MessageConstants.Project.CustomerLocked, statusCode: HttpStatusCode.Conflict);
            }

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
            project.Revision++;
            return AppResponse.Success();
        }, cancellationToken: cancellationToken);
    }
}
