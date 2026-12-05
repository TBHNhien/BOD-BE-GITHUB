using System.Runtime.CompilerServices;
using Application.Common.Constants;
using Domain.Entities.Business;
using Domain.Enums;
using FluentValidation;

namespace Application.Handlers.Projects.DTOs;

[System.Text.Json.Serialization.JsonUnmappedMemberHandling(System.Text.Json.Serialization.JsonUnmappedMemberHandling.Disallow)]
public class ProjectPhaseRequest
{
    public long ExpectedProjectRevision { get; set; }
    private readonly HashSet<string> _specified = [];

    public string? Code { get; set => field = Track(value?.Trim()); }
    public string? Name { get; set => field = Track(value?.Trim()); }
    public string? Description { get; set => field = Track(value?.Trim()); }
    public int? Sequence { get; set => field = Track(value); }
    public string? Status { get; set => field = Track(value?.Trim()); }
    public decimal? ProgressPercent { get; set => field = Track(value); }
    public DateOnly? PlannedStartDate { get; set => field = Track(value); }
    public DateOnly? PlannedEndDate { get; set => field = Track(value); }
    public DateOnly? ActualStartDate { get; set => field = Track(value); }
    public DateOnly? ActualEndDate { get; set => field = Track(value); }
    public DateOnly? AcceptedDate { get; set => field = Track(value); }
    public string? Notes { get; set => field = Track(value?.Trim()); }
    public ulong? OwnerUserId { get; set => field = Track(value); }
    public string? BlockerSummary { get; set => field = Track(value?.Trim()); }
    public string? NextAction { get; set => field = Track(value?.Trim()); }
    public DateOnly? NextActionDueDate { get; set => field = Track(value); }

    public DateOnly? ReportDate { get; set; }
    public ProjectFinanceUpdateRequest? Finance { get; set; }
    public bool? IsGeneralFinance { get; set => field = Track(value); }
    public decimal? PlannedProgressPercent { get; set => field = Track(value); }
    public decimal? AllocatedValue { get; set => field = Track(value); }
    public decimal? TaxAmount { get; set => field = Track(value); }
    public DateOnly? ExpectedAcceptanceDate { get; set => field = Track(value); }
    public DateOnly? ExpectedPaymentDate { get; set => field = Track(value); }
    public decimal? ExpectedPaymentAmount { get; set => field = Track(value); }
    public string? ExpectedPaymentCondition { get; set => field = Track(value); }

    internal bool Specifies(string property) => _specified.Contains(property);

    private T Track<T>(T value, [CallerMemberName] string property = "")
    {
        _specified.Add(property);
        return value;
    }

    internal void ApplyTo(ProjectPhase phase)
    {
        phase.Code = Code ?? phase.Code;
        phase.Name = Name ?? phase.Name;
        phase.Sequence = Sequence ?? phase.Sequence;
        phase.Status = Status == null ? phase.Status : Enum.Parse<ProjectPhaseStatus>(Status);
        if (Specifies(nameof(IsGeneralFinance)) && IsGeneralFinance.HasValue) phase.IsGeneralFinance = IsGeneralFinance.Value;
        if (Specifies(nameof(AllocatedValue))) phase.AllocatedValue = AllocatedValue;
        if (Specifies(nameof(TaxAmount))) phase.TaxAmount = TaxAmount;
        if (Specifies(nameof(ExpectedAcceptanceDate))) phase.ExpectedAcceptanceDate = ExpectedAcceptanceDate;
        if (Specifies(nameof(ExpectedPaymentDate))) phase.ExpectedPaymentDate = ExpectedPaymentDate;
        if (Specifies(nameof(ExpectedPaymentAmount))) phase.ExpectedPaymentAmount = ExpectedPaymentAmount;
        if (Specifies(nameof(ExpectedPaymentCondition))) phase.ExpectedPaymentCondition = ExpectedPaymentCondition;
        if (Specifies(nameof(Description))) phase.Description = Description;
        if (Specifies(nameof(PlannedStartDate))) phase.PlannedStartDate = PlannedStartDate;
        if (Specifies(nameof(PlannedEndDate))) phase.PlannedEndDate = PlannedEndDate;
        if (Specifies(nameof(ActualStartDate))) phase.ActualStartDate = ActualStartDate;
        if (Specifies(nameof(ActualEndDate))) phase.ActualEndDate = ActualEndDate;
        if (Specifies(nameof(AcceptedDate))) phase.AcceptedDate = AcceptedDate;
        if (Specifies(nameof(Notes))) phase.Notes = Notes;
        if (Specifies(nameof(OwnerUserId))) phase.OwnerUserId = OwnerUserId;
        if (Specifies(nameof(BlockerSummary))) phase.BlockerSummary = BlockerSummary;
        if (Specifies(nameof(NextAction))) phase.NextAction = NextAction;
        if (Specifies(nameof(NextActionDueDate))) phase.NextActionDueDate = NextActionDueDate;
    }
}

internal class ProjectPhaseRequestValidator : AbstractValidator<ProjectPhaseRequest>
{
    public ProjectPhaseRequestValidator(bool creating)
    {
        RuleFor(x => x.Code).NotEmpty().ProjectText(100)
            .When(x => !creating && x.Specifies(nameof(x.Code)));
        RuleFor(x => x.Name).NotEmpty().ProjectText(200)
            .When(x => creating || x.Specifies(nameof(x.Name)));
        RuleFor(x => x.Sequence).NotNull().GreaterThan(0)
            .When(x => (!creating && x.Specifies(nameof(x.Sequence))) || (creating && x.Sequence.HasValue));
        RuleFor(x => x.Status).NotEmpty().IsEnumName(typeof(ProjectPhaseStatus), caseSensitive: true)
            .When(x => x.Specifies(nameof(x.Status)));
        RuleFor(x => x.ProgressPercent).InclusiveBetween(0m, 100m).PrecisionScale(5, 2, true)
            .When(x => x.Specifies(nameof(x.ProgressPercent)));
        RuleFor(x => x.PlannedProgressPercent).InclusiveBetween(0m, 100m).PrecisionScale(5, 2, true);
        RuleFor(x => x.AllocatedValue).ProjectAmount(); RuleFor(x => x.TaxAmount).ProjectAmount();
        RuleFor(x => x.ExpectedPaymentAmount).ProjectAmount(); RuleFor(x => x.ExpectedPaymentCondition).MaximumLength(2000);
        RuleFor(x => x.ReportDate).NotNull().When(x => x.Specifies(nameof(x.ProgressPercent)) || x.Specifies(nameof(x.PlannedProgressPercent)));
        RuleFor(x => x.Description).ProjectText(2000);
        RuleFor(x => x.Notes).ProjectText(2000);
        RuleFor(x => x.BlockerSummary).ProjectText(2000);
        RuleFor(x => x.NextAction).ProjectText(2000);
        RuleFor(x => x.OwnerUserId).InclusiveBetween(1UL, (ulong)long.MaxValue).When(x => x.OwnerUserId.HasValue);
    }
}

internal class ProjectPhaseStateValidator : AbstractValidator<ProjectPhase>
{
    public ProjectPhaseStateValidator(DateOnly today)
    {
        RuleFor(x => x.PlannedEndDate).GreaterThanOrEqualTo(x => x.PlannedStartDate).When(x => x.PlannedStartDate.HasValue && x.PlannedEndDate.HasValue);
        RuleFor(x => x.ActualEndDate).GreaterThanOrEqualTo(x => x.ActualStartDate).When(x => x.ActualStartDate.HasValue && x.ActualEndDate.HasValue);
        RuleFor(x => x.AcceptedDate).GreaterThanOrEqualTo(x => x.ActualEndDate ?? x.ActualStartDate).When(x => x.AcceptedDate.HasValue && (x.ActualEndDate.HasValue || x.ActualStartDate.HasValue));
        RuleFor(x => x.ActualStartDate).LessThanOrEqualTo(today);
        RuleFor(x => x.ActualEndDate).LessThanOrEqualTo(today);
        RuleFor(x => x.AcceptedDate).LessThanOrEqualTo(today);
    }
}
