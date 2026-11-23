using Application.Common.Constants;
using Domain.Entities.Business;
using FluentValidation;

namespace Application.Handlers.Projects.DTOs;

public class ProjectFinanceRequest
{
    public decimal? ContractRevenue { get; set; }
    public decimal? BudgetCost { get; set; }
    public decimal? ActualCostCumulative { get; set; }
    public decimal? ForecastPnL { get; set; }
    public string Currency { get; set => field = value?.Trim().ToUpperInvariant() ?? string.Empty; } = "VND";
    public string? Notes { get; set => field = string.IsNullOrWhiteSpace(value) ? null : value.Trim(); }

    internal ProjectFinance ToSnapshot(ulong authorId, DateTime recordedAt) => new()
    {
        ContractRevenue = ContractRevenue!.Value,
        BudgetCost = BudgetCost!.Value,
        ActualCostCumulative = ActualCostCumulative!.Value,
        ForecastPnL = ForecastPnL,
        Currency = Currency,
        Notes = Notes,
        CreatedByUserId = authorId,
        RecordedAt = recordedAt.AddTicks(-(recordedAt.Ticks % TimeSpan.TicksPerMicrosecond))
    };
}

internal class ProjectFinanceRequestValidator : AbstractValidator<ProjectFinanceRequest>
{
    public ProjectFinanceRequestValidator()
    {
        RuleFor(x => x.ContractRevenue).NotNull().GreaterThanOrEqualTo(0m).PrecisionScale(19, 2, true);
        RuleFor(x => x.BudgetCost).NotNull().GreaterThanOrEqualTo(0m).PrecisionScale(19, 2, true);
        RuleFor(x => x.ActualCostCumulative).NotNull().GreaterThanOrEqualTo(0m).PrecisionScale(19, 2, true);
        RuleFor(x => x.ForecastPnL).PrecisionScale(19, 2, true);
        RuleFor(x => x.Currency).Matches(@"\A[A-Z]{3}\z");
        RuleFor(x => x.Notes).MaximumLength(2000)
            .Must(notes => notes == null || !notes.Contains('\0')).WithMessage(_ => MessageConstants.Validation.NoNullCharacters("Notes"));
    }
}
