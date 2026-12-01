using System.Net;
using Application.Common.Constants;
using Application.Common.Helpers;
using Application.Common.Models;
using Application.Interfaces.Persistence;
using Application.Interfaces.Repositories.Business;
using Application.Interfaces.Repositories.System;
using Application.Interfaces.Services;
using Domain.Entities.Business;
using Domain.Enums;
using MediatR;

namespace Application.Handlers.Projects.Commands.CreateProject;

public class CreateProjectCommandHandler(
    IProjectRepository projectRepository,
    IUserRepository userRepository,
    IUnitOfWork unitOfWork,
    ICurrentUserService currentUser,
    IDateTimeService dateTime) : IRequestHandler<CreateProjectCommand, AppResponse>
{
    public Task<AppResponse> Handle(CreateProjectCommand request, CancellationToken cancellationToken)
    {
        return unitOfWork.ExecuteWithCodeRetryAsync<Project, AppResponse>(async ct =>
        {
            if (request.CustomerPartnerId is not { } customerId ||
                !await projectRepository.LockCustomerAsync(customerId, ct))
                return AppResponse.Fail(MessageConstants.Project.CustomerInvalid);

            if (request.ManagerUserId is { } managerId && !await userRepository.AnyAsync(x => x.Id == managerId, ct))
                return AppResponse.Fail(MessageConstants.User.NotFound);

            if (request.IndustryIds is { Length: > 0 } ids &&
                await projectRepository.CountIndustriesAsync(ids, ct) != ids.Length)
                return AppResponse.Fail(MessageConstants.Project.IndustryNotFound);

            var code = await EntityCodeGenerator.GenerateAsync(request.Name, "PROJECT", projectRepository.CodeExistsAsync, ct);
            if (code == null)
                return AppResponse.Fail(MessageConstants.Project.AlreadyExists, statusCode: HttpStatusCode.Conflict);

            var configuration = new ProjectConfiguration();
            request.Configuration!.ApplyTo(configuration);

            var project = new Project
            {
                Code = code,
                Status = nameof(ProjectStatus.PLANNED),
                ScheduleStatus = nameof(ScheduleStatus.NOT_ASSESSED),
                ProgressPercent = 0,
                Configuration = configuration,
                ProjectIndustries = (request.IndustryIds ?? [])
                    .Select(id => new ProjectIndustry { IndustryId = id })
                    .ToList()
            };
            request.ApplyTo(project);

            if (request.InitialFinance != null)
            {
                if (currentUser.UserId is not { } userId || userId is 0 or > (ulong)long.MaxValue ||
                    !await userRepository.AnyAsync(u => u.Id == userId, ct))
                    return AppResponse.Fail(MessageConstants.User.NotFound, statusCode: HttpStatusCode.Unauthorized);

                project.Finances.Add(request.InitialFinance.ToSnapshot(userId, dateTime.UtcNow));
            }

            projectRepository.Add(project);
            return AppResponse.Success();
        }, cancellationToken: cancellationToken);
    }
}
