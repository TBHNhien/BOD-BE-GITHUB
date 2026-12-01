using Application.Common.Constants;
using Domain.Entities.Business;
using FluentValidation;

namespace Application.Handlers.Projects.DTOs;

public class ProjectPhaseFinanceRequest
{
    public decimal? AllocatedValue { get; set; }
    public decimal? BudgetCost { get; set; }
    public decimal? ActualCostCumulative { get; set; }
    public decimal? EstimatedRemainingCost { get; set; }
    public decimal? AcceptedAmountCumulative { get; set; }
    public decimal? RecognizedRevenueCumulative { get; set; }
    public decimal? ReceivedAmountCumulative { get; set; }
    public decimal? PaidCostCumulative { get; set; }
    public DateOnly? ExpectedPaymentDate { get; set; }
    public decimal? ExpectedPaymentAmount { get; set; }
    public DateTimeOffset? RecordedAt { get; set; }
    public string? Notes { get; set => field = string.IsNullOrWhiteSpace(value) ? null : value.Trim(); }

    internal ProjectPhaseFinance ToSnapshot(ulong phaseId, ulong userId, DateTime recordedAt) => new()
    {
        PhaseId = phaseId,
        AllocatedValue = AllocatedValue,
        BudgetCost = BudgetCost,
        ActualCostCumulative = ActualCostCumulative,
        EstimatedRemainingCost = EstimatedRemainingCost,
        AcceptedAmountCumulative = AcceptedAmountCumulative,
        RecognizedRevenueCumulative = RecognizedRevenueCumulative,
        ReceivedAmountCumulative = ReceivedAmountCumulative,
        PaidCostCumulative = PaidCostCumulative,
        ExpectedPaymentDate = ExpectedPaymentDate,
        ExpectedPaymentAmount = ExpectedPaymentAmount,
        Notes = Notes,
        CreatedByUserId = userId,
        RecordedAt = recordedAt
    };

    internal bool Decreases(ProjectPhaseFinance previous) =>
        ActualCostCumulative < previous.ActualCostCumulative ||
        AcceptedAmountCumulative < previous.AcceptedAmountCumulative ||
        RecognizedRevenueCumulative < previous.RecognizedRevenueCumulative ||
        ReceivedAmountCumulative < previous.ReceivedAmountCumulative ||
        PaidCostCumulative < previous.PaidCostCumulative;

    internal bool HasOnlyAllocationAdjustment() =>
        AllocatedValue.HasValue && Notes != null &&
        BudgetCost == null && ActualCostCumulative == null && EstimatedRemainingCost == null &&
        AcceptedAmountCumulative == null && RecognizedRevenueCumulative == null &&
        ReceivedAmountCumulative == null && PaidCostCumulative == null &&
        ExpectedPaymentDate == null && ExpectedPaymentAmount == null;

    internal ProjectPhaseFinance ToAllocationAdjustment(ProjectPhaseFinance previous, ulong userId, DateTime recordedAt) => new()
    {
        PhaseId = previous.PhaseId,
        AllocatedValue = AllocatedValue,
        BudgetCost = previous.BudgetCost,
        ActualCostCumulative = previous.ActualCostCumulative,
        EstimatedRemainingCost = previous.EstimatedRemainingCost,
        AcceptedAmountCumulative = previous.AcceptedAmountCumulative,
        RecognizedRevenueCumulative = previous.RecognizedRevenueCumulative,
        ReceivedAmountCumulative = previous.ReceivedAmountCumulative,
        PaidCostCumulative = previous.PaidCostCumulative,
        ExpectedPaymentDate = previous.ExpectedPaymentDate,
        ExpectedPaymentAmount = previous.ExpectedPaymentAmount,
        Notes = Notes,
        CreatedByUserId = userId,
        RecordedAt = recordedAt
    };
}

internal class ProjectPhaseFinanceRequestValidator : AbstractValidator<ProjectPhaseFinanceRequest>
{
    public ProjectPhaseFinanceRequestValidator()
    {
        RuleFor(x => x.AllocatedValue).ProjectAmount();
        RuleFor(x => x.BudgetCost).ProjectAmount();
        RuleFor(x => x.ActualCostCumulative).ProjectAmount();
        RuleFor(x => x.EstimatedRemainingCost).ProjectAmount();
        RuleFor(x => x.AcceptedAmountCumulative).ProjectAmount();
        RuleFor(x => x.RecognizedRevenueCumulative).ProjectAmount();
        RuleFor(x => x.ReceivedAmountCumulative).ProjectAmount();
        RuleFor(x => x.PaidCostCumulative).ProjectAmount();
        RuleFor(x => x.ExpectedPaymentAmount).ProjectAmount()
            .Must((request, amount) => amount.HasValue == request.ExpectedPaymentDate.HasValue)
            .WithMessage(_ => MessageConstants.Project.ExpectedPaymentPairRequired);
        RuleFor(x => x.Notes).ProjectText(2000);
    }
}
