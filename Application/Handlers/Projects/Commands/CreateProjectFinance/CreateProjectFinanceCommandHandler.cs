using System.Net;
using Application.Common.Constants;
using Application.Common.Models;
using Application.Handlers.Projects.DTOs;
using Application.Interfaces.Persistence;
using Application.Interfaces.Repositories.Business;
using Application.Interfaces.Repositories.System;
using Application.Interfaces.Services;
using FluentValidation;
using FluentValidation.Results;
using MediatR;

namespace Application.Handlers.Projects.Commands.CreateProjectFinance;

public class CreateProjectFinanceCommandHandler(
    IProjectRepository projectRepository,
    IUserRepository userRepository,
    IUnitOfWork unitOfWork,
    ICurrentUserService currentUser,
    IDateTimeService dateTime)
    : IRequestHandler<CreateProjectFinanceCommand, AppResponse<ProjectFinanceResponse>>
{
    public async Task<AppResponse<ProjectFinanceResponse>> Handle(
        CreateProjectFinanceCommand request, CancellationToken cancellationToken)
    {
        if (currentUser.UserId is not { } userId || userId is 0 or > (ulong)long.MaxValue)
            return AppResponse<ProjectFinanceResponse>.Fail(
                MessageConstants.User.NotFound, statusCode: HttpStatusCode.Unauthorized);

        var author = await userRepository.FirstOrDefaultAsync(
            predicate: u => u.Id == userId, asNoTracking: true, cancellationToken: cancellationToken);
        if (author == null)
            return AppResponse<ProjectFinanceResponse>.Fail(
                MessageConstants.User.NotFound, statusCode: HttpStatusCode.Unauthorized);

        return await unitOfWork.ExecuteInTransactionAsync(async ct =>
        {
            var project = await projectRepository.GetForUpdateAsync(request.Id, false, false, ct);
            if (project == null)
                return AppResponse<ProjectFinanceResponse>.Fail(
                    MessageConstants.Project.NotFound, statusCode: HttpStatusCode.NotFound);

            if (await projectRepository.HasRollupAsync(project.Id, ct) ||
                await projectRepository.AnyAsync(p => p.Id == project.Id && p.Phases.Any(), ct))
                return AppResponse<ProjectFinanceResponse>.Fail(
                    MessageConstants.Project.ManualFinanceConflict, statusCode: HttpStatusCode.Conflict);

            var contract = await projectRepository.GetContractAsync(project.Id, ct);
            if (contract != null && request.ContractRevenue != contract.ContractValue)
                return AppResponse<ProjectFinanceResponse>.Fail(MessageConstants.Project.ContractRevenueMismatch);

            var latestFinance = await projectRepository.GetLatestProjectFinanceAsync(project.Id, ct);
            if (latestFinance != null &&
                request.ActualCostCumulative!.Value < latestFinance.ActualCostCumulative &&
                string.IsNullOrWhiteSpace(request.Notes))
            {
                throw new ValidationException([
                    new ValidationFailure(nameof(request.Notes), MessageConstants.Validation.FinanceAdjustmentNotesRequired)
                ]);
            }

            var finance = request.ToSnapshot(author.Id, dateTime.UtcNow);
            if (contract != null)
                finance.Currency = contract.Currency;
            project.Finances.Add(finance);
            await projectRepository.SaveChangesAsync(ct);
            var authorName = author.FullName;
            return AppResponse<ProjectFinanceResponse>.Success(new ProjectFinanceResponse(
                finance.Id, finance.ProjectId, finance.ContractRevenue, finance.BudgetCost,
                finance.ActualCostCumulative, finance.EstimatedRemainingCost, finance.ForecastPnL,
                finance.Currency, finance.Notes, finance.CreatedByUserId, authorName.Length == 0 ? null : authorName,
                finance.RecordedAt, finance.SnapshotSource, finance.AcceptedAmountCumulative,
                finance.RecognizedRevenueCumulative, finance.ReceivedAmountCumulative, finance.PaidCostCumulative));
        }, cancellationToken: cancellationToken);
    }
}
