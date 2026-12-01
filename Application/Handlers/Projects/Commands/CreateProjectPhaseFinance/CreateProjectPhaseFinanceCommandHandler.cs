using System.Net;
using Application.Common.Constants;
using Application.Common.Models;
using Application.Handlers.Projects.DTOs;
using Application.Handlers.Projects.Services;
using Application.Interfaces.Persistence;
using Application.Interfaces.Repositories.Business;
using Application.Interfaces.Repositories.System;
using Application.Interfaces.Services;
using Domain.Enums;
using FluentValidation;
using FluentValidation.Results;
using MediatR;

namespace Application.Handlers.Projects.Commands.CreateProjectPhaseFinance;

public class CreateProjectPhaseFinanceCommandHandler(
    IProjectRepository projects, IUserRepository users, IUnitOfWork unitOfWork, ProjectFinanceRollup rollup,
    ICurrentUserService currentUser, IDateTimeService clock)
    : IRequestHandler<CreateProjectPhaseFinanceCommand, AppResponse<ProjectPhaseFinanceResponse>>
{
    public async Task<AppResponse<ProjectPhaseFinanceResponse>> Handle(
        CreateProjectPhaseFinanceCommand request, CancellationToken cancellationToken)
    {
        if (currentUser.UserId is not { } userId || userId is 0 or > (ulong)long.MaxValue ||
            !await users.AnyAsync(u => u.Id == userId, cancellationToken))
            return AppResponse<ProjectPhaseFinanceResponse>.Fail(MessageConstants.User.NotFound, statusCode: HttpStatusCode.Unauthorized);

        return await unitOfWork.ExecuteInTransactionAsync(async ct =>
        {
            var project = await projects.GetForUpdateAsync(request.ProjectId, false, false, ct);
            if (project == null)
                return AppResponse<ProjectPhaseFinanceResponse>.Fail(MessageConstants.Project.NotFound, statusCode: HttpStatusCode.NotFound);

            var phase = await projects.GetPhaseAsync(project.Id, request.PhaseId, ct);
            if (phase == null)
                return AppResponse<ProjectPhaseFinanceResponse>.Fail(MessageConstants.Project.PhaseNotFound, statusCode: HttpStatusCode.NotFound);
            var contract = await projects.GetContractAsync(project.Id, ct);
            if (contract == null)
                return AppResponse<ProjectPhaseFinanceResponse>.Fail(MessageConstants.Project.ContractRequired, statusCode: HttpStatusCode.Conflict);

            var previous = await projects.GetLatestPhaseFinanceAsync(phase.Id, ct);
            var isCancelled = phase.Status == ProjectPhaseStatus.CANCELLED;
            if (isCancelled && previous == null)
                return AppResponse<ProjectPhaseFinanceResponse>.Fail(
                    MessageConstants.Project.CancelledPhaseFinanceNotFound, statusCode: HttpStatusCode.Conflict);
            if (isCancelled && !request.HasOnlyAllocationAdjustment())
                return AppResponse<ProjectPhaseFinanceResponse>.Fail(MessageConstants.Project.CancelledPhaseAllocationOnly);

            var latestProjectAt = await projects.GetLatestProjectFinanceAtAsync(project.Id, ct);
            var now = ProjectFinanceRollup.ToDatabaseTime(clock.UtcNow);
            var recordedAt = ProjectFinanceRollup.ToDatabaseTime(request.RecordedAt?.UtcDateTime ?? now);
            if (recordedAt > now || recordedAt < latestProjectAt || recordedAt < previous?.RecordedAt)
                throw new ValidationException([new ValidationFailure(nameof(request.RecordedAt), MessageConstants.Project.PhaseFinanceRecordedAt)]);
            if (previous != null && request.Decreases(previous) && request.Notes == null)
                throw new ValidationException([new ValidationFailure(nameof(request.Notes), MessageConstants.Validation.FinanceAdjustmentNotesRequired)]);

            var snapshot = isCancelled
                ? request.ToAllocationAdjustment(previous!, userId, recordedAt)
                : request.ToSnapshot(phase.Id, userId, recordedAt);
            projects.AddPhaseFinance(snapshot);
            await projects.SaveChangesAsync(ct);
            await rollup.AppendAsync(project, contract, userId, recordedAt, ct);
            return AppResponse<ProjectPhaseFinanceResponse>.Success(
                ProjectPhaseFinanceResponse.From(snapshot, contract.Currency), statusCode: HttpStatusCode.Created);
        }, cancellationToken: cancellationToken);
    }
}
