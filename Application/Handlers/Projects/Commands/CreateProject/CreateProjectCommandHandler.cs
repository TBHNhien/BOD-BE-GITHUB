using System.Net;
using Application.Common.Constants;
using Application.Common.Helpers;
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
    IUnitOfWork unitOfWork) : IRequestHandler<CreateProjectCommand, AppResponse<CreateProjectResponse>>
{
    public Task<AppResponse<CreateProjectResponse>> Handle(CreateProjectCommand request, CancellationToken cancellationToken)
    {
        return unitOfWork.ExecuteWithCodeRetryAsync<Project, AppResponse<CreateProjectResponse>>(async ct =>
        {
            // Khách hàng không bắt buộc khi tạo; có gửi thì phải hợp lệ (gán sau qua PUT được).
            if (request.CustomerPartnerId is { } customerId &&
                !await projectRepository.LockCustomerAsync(customerId, ct))
                return AppResponse<CreateProjectResponse>.Fail(MessageConstants.Project.CustomerInvalid);

            if (request.ManagerUserId is { } managerId && !await userRepository.AnyAsync(x => x.Id == managerId, ct))
                return AppResponse<CreateProjectResponse>.Fail(MessageConstants.User.NotFound);

            if (request.IndustryIds is { Length: > 0 } ids &&
                await projectRepository.CountIndustriesAsync(ids, ct) != ids.Length)
                return AppResponse<CreateProjectResponse>.Fail(MessageConstants.Project.IndustryNotFound);

            var code = await EntityCodeGenerator.GenerateAsync(request.Name, "PROJECT", projectRepository.CodeExistsAsync, ct);
            if (code == null)
                return AppResponse<CreateProjectResponse>.Fail(
                    MessageConstants.Project.AlreadyExists, statusCode: HttpStatusCode.Conflict);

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

            projectRepository.Add(project);
            await projectRepository.SaveChangesAsync(ct);
            return AppResponse<CreateProjectResponse>.Success(
                new CreateProjectResponse(project.Id, project.Code), statusCode: HttpStatusCode.Created);
        }, cancellationToken: cancellationToken);
    }
}
