using System.Net;
using Application.Common.Constants;
using Application.Common.Helpers;
using Application.Common.Models;
using Application.Handlers.Projects.Services;
using Application.Interfaces.Persistence;
using Application.Interfaces.Repositories.Business;
using Application.Interfaces.Repositories.System;
using Domain.Entities.Business;
using Domain.Enums;
using Domain.Exceptions;
using MediatR;
namespace Application.Handlers.Projects.Commands.CreateProject;

public class CreateProjectCommandHandler(IProjectRepository projects, IUserRepository users,
    IUnitOfWork uow, ProjectDossierService service) : IRequestHandler<CreateProjectCommand, AppResponse<CreateProjectResponse>>
{
    public Task<AppResponse<CreateProjectResponse>> Handle(CreateProjectCommand r, CancellationToken ct) =>
        uow.ExecuteWithCodeRetryAsync<Project, AppResponse<CreateProjectResponse>>(async token =>
        {
            if (r.CustomerPartnerId is { } c && !await projects.LockCustomerAsync(c, token)) throw new ProjectDossierException(400, MessageConstants.Project.CustomerInvalid);
            if (r.ManagerUserId is { } m && !await users.AnyAsync(x => x.Id == m, token)) throw new ProjectDossierException(400, MessageConstants.User.NotFound);
            if (r.IndustryIds is { Length: > 0 } ids && await projects.CountIndustriesAsync(ids, token) != ids.Length) throw new ProjectDossierException(400, MessageConstants.Project.IndustryNotFound);
            var code = await EntityCodeGenerator.GenerateAsync(r.Name, "PROJECT", projects.CodeExistsAsync, token);
            if (code == null)
                throw new ProjectDossierException(409, MessageConstants.Project.AlreadyExists);
            var p = new Project
            {
                Code = code,
                Status = nameof(ProjectStatus.PLANNED),
                ScheduleStatus = nameof(ScheduleStatus.NOT_ASSESSED),
                ProjectIndustries = (r.IndustryIds ?? []).Select(i => new ProjectIndustry { IndustryId = i }).ToList()
            };
            r.ApplyTo(p);
            if (r.Configuration != null) { p.Configuration = new(); r.Configuration.ApplyTo(p.Configuration); }
            projects.Add(p); await projects.SaveChangesAsync(token);
            await service.ApplyProjectGroupsAsync(p, r, token);
            p.Revision = 1;
            await projects.SaveChangesAsync(token);
            return AppResponse<CreateProjectResponse>.Success(new(p.Id, p.Code, p.Revision), statusCode: HttpStatusCode.Created);
        }, cancellationToken: ct);
}
