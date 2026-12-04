using System.Net;
using Application.Common.Constants;
using Application.Common.Models;
using Application.Handlers.Projects.DTOs;
using Application.Interfaces.Persistence;
using Application.Interfaces.Repositories.Business;
using Application.Interfaces.Repositories.System;
using Application.Interfaces.Services;
using Domain.Entities.Business;
using MediatR;

namespace Application.Handlers.Projects.Commands.CreateProjectProgressReport;

public class CreateProjectProgressReportCommandHandler(
    IProjectRepository projectRepository,
    IUserRepository userRepository,
    IUnitOfWork unitOfWork,
    ICurrentUserService currentUser,
    IDateTimeService dateTime)
    : IRequestHandler<CreateProjectProgressReportCommand, AppResponse<ProjectProgressReportResponse>>
{
    public async Task<AppResponse<ProjectProgressReportResponse>> Handle(
        CreateProjectProgressReportCommand request, CancellationToken cancellationToken)
    {
        if (currentUser.UserId is not { } userId || userId is 0 or > (ulong)long.MaxValue)
            return AppResponse<ProjectProgressReportResponse>.Fail(
                MessageConstants.User.NotFound, statusCode: HttpStatusCode.Unauthorized);

        var author = await userRepository.FirstOrDefaultAsync(
            predicate: u => u.Id == userId, asNoTracking: true, cancellationToken: cancellationToken);
        if (author == null)
            return AppResponse<ProjectProgressReportResponse>.Fail(
                MessageConstants.User.NotFound, statusCode: HttpStatusCode.Unauthorized);

        var report = await unitOfWork.ExecuteInTransactionAsync(async ct =>
        {
            var project = await projectRepository.GetForUpdateAsync(request.Id, false, false, ct);
            if (project == null)
                return null;

            Application.Common.Helpers.ProjectRevisionGuard.Check(project, request.ExpectedProjectRevision);
            if (project.Status is nameof(Domain.Enums.ProjectStatus.ACCEPTED) or nameof(Domain.Enums.ProjectStatus.CANCELLED))
                throw new Domain.Exceptions.ProjectDossierException(409, MessageConstants.ProjectDossier.ReopenForProgressRequired);
            project.Revision++;
            project.ProgressPercent = request.ProgressPercent!.Value;
            project.ScheduleStatus = request.ScheduleStatus;

            var recordedAt = dateTime.UtcNow;
            var history = new ProjectProgressHistory
            {
                ProjectId = project.Id,
                ProgressPercent = project.ProgressPercent,
                ScheduleStatus = project.ScheduleStatus,
                Summary = request.Summary,
                Blockers = request.Blockers,
                UpdatedByUserId = author.Id,
                // Match PostgreSQL timestamp precision so both endpoints return the same value.
                RecordedAt = recordedAt.AddTicks(-(recordedAt.Ticks % TimeSpan.TicksPerMicrosecond))
            };
            project.ProgressHistories.Add(history);
            return history;
        }, cancellationToken: cancellationToken);

        if (report == null)
            return AppResponse<ProjectProgressReportResponse>.Fail(
                MessageConstants.Project.NotFound, statusCode: HttpStatusCode.NotFound);

        var authorName = author.FullName;
        return AppResponse<ProjectProgressReportResponse>.Success(new ProjectProgressReportResponse(
            report.Id, report.ProjectId, report.ProgressPercent, report.ScheduleStatus,
            report.Summary, report.Blockers, report.UpdatedByUserId,
            authorName.Length == 0 ? null : authorName, report.RecordedAt));
    }
}
