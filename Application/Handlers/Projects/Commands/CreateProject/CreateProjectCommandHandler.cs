using System.Net;
using Application.Common.Constants;
using Application.Common.Models;
using Application.Interfaces.Persistence;
using Application.Interfaces.Repositories.Business;
using Application.Interfaces.Repositories.System;
using Domain.Entities.Business;
using Domain.Enums;
using MediatR;

namespace Application.Handlers.Projects.Commands.CreateProject;

public class CreateProjectCommandHandler(
    IProjectRepository projectRepository,
    IUserRepository userRepository,
    IUnitOfWork unitOfWork) : IRequestHandler<CreateProjectCommand, AppResponse>
{
    public Task<AppResponse> Handle(CreateProjectCommand request, CancellationToken cancellationToken)
    {
        return unitOfWork.ExecuteInTransactionAsync(async ct =>
        {
            if (await projectRepository.CodeExistsAsync(request.Code, cancellationToken: ct))
                return AppResponse.Fail(MessageConstants.Project.AlreadyExists, statusCode: HttpStatusCode.Conflict);

            if (request.ManagerUserId is { } managerId && !await userRepository.AnyAsync(x => x.Id == managerId, ct))
                return AppResponse.Fail(MessageConstants.User.NotFound);

            if (request.IndustryIds is { Length: > 0 } ids &&
                await projectRepository.CountIndustriesAsync(ids, ct) != ids.Length)
                return AppResponse.Fail(MessageConstants.Project.IndustryNotFound);

            var configuration = new ProjectConfiguration();
            request.Configuration!.ApplyTo(configuration);

            var project = new Project
            {
                Status = nameof(ProjectStatus.PLANNED),
                ScheduleStatus = nameof(ScheduleStatus.NOT_ASSESSED),
                ProgressPercent = 0,
                Configuration = configuration,
                ProjectIndustries = (request.IndustryIds ?? [])
                    .Select(id => new ProjectIndustry { IndustryId = id })
                    .ToList()
            };
            request.ApplyTo(project);

            projectRepository.Add(project);
            return AppResponse.Success();
        }, cancellationToken: cancellationToken);
    }
}
