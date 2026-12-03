using Application.Common.Constants;
using Application.Handlers.Projects.DTOs;
using Application.Interfaces.Repositories.Business;
using Application.Interfaces.Repositories.System;
using Application.Interfaces.Services;
using Domain.Entities.Business;
using Domain.Enums;
using FluentValidation;
using FluentValidation.Results;

namespace Application.Handlers.Projects.Services;

public class ProjectFinanceRollup(
    IProjectRepository projects,
    IUserRepository users,
    ICurrentUserService currentUser,
    IDateTimeService clock)
{
    private const decimal MaxStoredAmount = 99_999_999_999_999_999.99m;

    // Call while the Project is locked in a unit of work. Flush so the snapshot query sees the change.
    public async Task RefreshAsync(
        Project project, ProjectContract? contract, CancellationToken cancellationToken, bool contractTermsChanged = false)
    {
        if (contract == null || !await projects.AnyAsync(
                p => p.Id == project.Id &&
                    (p.Finances.Any(f => f.SnapshotSource == ProjectFinanceSnapshotSource.PHASE_ROLLUP) ||
                     p.Phases.Any(phase => contractTermsChanged || phase.Finances.Any())), cancellationToken))
            return;

        if (currentUser.UserId is not { } userId || userId is 0 or > (ulong)long.MaxValue ||
            !await users.AnyAsync(u => u.Id == userId, cancellationToken))
            throw new ValidationException([new ValidationFailure("RecordedBy", MessageConstants.User.NotFound)]);

        var now = ToDatabaseTime(clock.UtcNow);
        var previous = await projects.GetLatestProjectFinanceAtAsync(project.Id, cancellationToken);
        var recordedAt = previous is { } lastRecordedAt && lastRecordedAt > now ? lastRecordedAt : now;
        await projects.SaveChangesAsync(cancellationToken);
        await AppendAsync(project, contract, userId, recordedAt, cancellationToken);
    }

    // After a Phase Finance insert is flushed, its generated ID also participates in the timestamp tie-break.
    public async Task AppendAsync(Project project, ProjectContract contract, ulong userId, DateTime recordedAt,
        CancellationToken cancellationToken)
    {
        var phases = await projects.GetPhaseRollupInputsAsync(project.Id, recordedAt, cancellationToken);
        var terms = ProjectContractTerms.Resolve(contract, contract.Addenda, DateOnly.FromDateTime(clock.SeaNow));
        var activeData = phases.Where(p => p.Status != ProjectPhaseStatus.CANCELLED || p.Finance != null)
            .Select(p => p.Finance).ToList();
        ValidateAllocation(terms.ContractValue, activeData, project.Status == nameof(ProjectStatus.ACCEPTED));

        var budget = SumKnown(activeData, f => f.BudgetCost);
        var actual = SumKnown(activeData, f => f.ActualCostCumulative);
        var remaining = SumKnown(activeData, f => f.EstimatedRemainingCost);
        project.Finances.Add(new ProjectFinance
        {
            ProjectId = project.Id,
            ContractRevenue = terms.ContractValue,
            Currency = contract.Currency,
            BudgetCost = budget,
            ActualCostCumulative = actual,
            EstimatedRemainingCost = remaining,
            ForecastPnL = terms.ContractValue - actual - remaining,
            AcceptedAmountCumulative = await projects.GetAcceptedTotalAsync(project.Id, cancellationToken),
            RecognizedRevenueCumulative = SumKnown(activeData, f => f.RecognizedRevenueCumulative),
            ReceivedAmountCumulative = SumKnown(activeData, f => f.ReceivedAmountCumulative),
            PaidCostCumulative = SumKnown(activeData, f => f.PaidCostCumulative),
            SnapshotSource = ProjectFinanceSnapshotSource.PHASE_ROLLUP,
            CreatedByUserId = userId,
            RecordedAt = recordedAt,
            ProjectRevision = project.Revision + 1,
            TermsAsOfDate = terms.AsOfDate
        });
    }

    public async Task ValidateAcceptanceAsync(ulong projectId, CancellationToken cancellationToken)
    {
        var contract = await projects.GetContractAsync(projectId, cancellationToken);
        var terms = contract == null ? null : ProjectContractTerms.Resolve(contract, contract.Addenda, DateOnly.FromDateTime(clock.SeaNow));
        if (contract == null || terms?.IsContractValid(contract) != true)
            throw new ValidationException([new ValidationFailure("Contract", MessageConstants.Project.AcceptanceContractRequired)]);

        var phases = await projects.GetPhaseRollupInputsAsync(projectId, ToDatabaseTime(clock.UtcNow), cancellationToken);
        if (!phases.Any(p => p.Status == ProjectPhaseStatus.ACCEPTED) ||
            phases.Any(p => p.Status is not (ProjectPhaseStatus.ACCEPTED or ProjectPhaseStatus.CANCELLED)))
            throw new ValidationException([new ValidationFailure("Phases", MessageConstants.Project.AcceptancePhasesRequired)]);

        var relevant = phases.Where(p => p.Status != ProjectPhaseStatus.CANCELLED || p.Finance != null)
            .Select(p => p.Finance).ToList();
        ValidateAllocation(terms!.ContractValue, relevant, true);
    }

    private static void ValidateAllocation(decimal contractValue, IReadOnlyList<ProjectPhaseFinance?> phases, bool complete)
    {
        var allocated = SumKnown(phases, f => f.AllocatedValue);
        if (phases.Sum(p => p?.AllocatedValue ?? 0) > contractValue)
            throw new ValidationException([new ValidationFailure("AllocatedValue", MessageConstants.Project.AllocationExceedsContract)]);
        if (complete && (allocated == null || allocated != contractValue))
            throw new ValidationException([new ValidationFailure("AllocatedValue", MessageConstants.Project.AllocationIncomplete)]);
    }

    private static decimal? SumKnown(IReadOnlyList<ProjectPhaseFinance?> phases, Func<ProjectPhaseFinance, decimal?> metric)
    {
        if (phases.Count == 0)
            return null;

        decimal total = 0;
        foreach (var phase in phases)
        {
            if (phase == null || metric(phase) is not { } amount)
                return null;

            total += amount;
        }

        if (total > MaxStoredAmount)
            throw new ValidationException([new ValidationFailure("Finance", MessageConstants.Project.RollupPrecisionExceeded)]);
        return total;
    }

    internal static DateTime ToDatabaseTime(DateTime utc) =>
        utc.AddTicks(-(utc.Ticks % TimeSpan.TicksPerMicrosecond));
}
