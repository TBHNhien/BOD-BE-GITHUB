using System.Runtime.CompilerServices;
using System.Text.Json.Serialization;
using Domain.Entities.Business;
using Domain.Enums;
using FluentValidation;
namespace Application.Handlers.Projects.DTOs;

[JsonUnmappedMemberHandling(JsonUnmappedMemberHandling.Disallow)]
public class ProjectPhaseRequest
{
    private readonly HashSet<string> specified = [];
    public long ExpectedProjectRevision { get; set; }
    public string? Name { get; set => field = Track(value?.Trim()); }
    public int? Sequence { get; set => field = Track(value); }
    public string? Status { get; set => field = Track(value?.Trim()); }
    public decimal? ContractValue { get; set => field = Track(value); }
    public decimal? TaxAmount { get; set => field = Track(value); }
    public decimal? Revenue { get; set => field = Track(value); }
    public decimal? ActualCost { get; set => field = Track(value); }
    public decimal? ReceivedAmount { get; set => field = Track(value); }
    public decimal? PaidAmount { get; set => field = Track(value); }
    public ProjectPhaseCashMonthRequest[]? MonthlyCash { get; set => field = Track(value); }
    public DateOnly? ActualStartDate { get; set => field = Track(value); }
    public DateOnly? ActualEndDate { get; set => field = Track(value); }
    public DateOnly? AcceptedDate { get; set => field = Track(value); }
    public string? Notes { get; set => field = Track(value?.Trim()); }
    public bool? IsGeneralFinance { get; set => field = Track(value); }
    internal bool Specifies(string name) => specified.Contains(name);
    private T Track<T>(T value, [CallerMemberName] string name = "") { specified.Add(name); return value; }
    internal ProjectFinanceUpdateRequest? FinanceUpdate()
    {
        var r = new ProjectFinanceUpdateRequest { ExpectedProjectRevision = ExpectedProjectRevision, Notes = Notes };
        if (Specifies(nameof(Revenue))) r.Revenue = Revenue;
        if (Specifies(nameof(ActualCost))) r.ActualCost = ActualCost;
        if (Specifies(nameof(ReceivedAmount))) r.ReceivedAmount = ReceivedAmount;
        if (Specifies(nameof(PaidAmount))) r.PaidAmount = PaidAmount;
        return r.ChangedFields.Length == 0 ? null : r;
    }
    internal void ApplyTo(ProjectPhase p)
    {
        if (Name != null) p.Name = Name;
        if (Sequence.HasValue) p.Sequence = Sequence.Value;
        if (Status != null) p.Status = Enum.Parse<ProjectPhaseStatus>(Status);
        if (Specifies(nameof(ContractValue))) p.AllocatedValue = ContractValue;
        if (Specifies(nameof(TaxAmount))) p.TaxAmount = TaxAmount;
        if (Specifies(nameof(ActualStartDate))) p.ActualStartDate = ActualStartDate;
        if (Specifies(nameof(ActualEndDate))) p.ActualEndDate = ActualEndDate;
        if (Specifies(nameof(AcceptedDate))) p.AcceptedDate = AcceptedDate;
        if (Specifies(nameof(Notes))) p.Notes = Notes;
        if (IsGeneralFinance.HasValue) p.IsGeneralFinance = IsGeneralFinance.Value;
    }
}
internal class ProjectPhaseRequestValidator : AbstractValidator<ProjectPhaseRequest>
{
    public ProjectPhaseRequestValidator(bool creating)
    {
        RuleFor(x => x.ExpectedProjectRevision).GreaterThanOrEqualTo(0);
        RuleFor(x => x.Name).NotEmpty().ProjectText(200).When(x => creating || x.Specifies(nameof(x.Name)));
        RuleFor(x => x.Sequence).NotNull().GreaterThan(0).When(x => x.Specifies(nameof(x.Sequence)));
        RuleFor(x => x.Status).NotEmpty().IsEnumName(typeof(ProjectPhaseStatus), true).When(x => x.Specifies(nameof(x.Status)));
        RuleFor(x => x.ContractValue).ProjectAmount(); RuleFor(x => x.TaxAmount).ProjectAmount();
        RuleFor(x => x.Revenue).ProjectAmount(); RuleFor(x => x.ActualCost).ProjectAmount();
        RuleFor(x => x.ReceivedAmount).ProjectAmount(); RuleFor(x => x.PaidAmount).ProjectAmount();
        RuleFor(x => x.MonthlyCash).NotNull().When(x => x.Specifies(nameof(x.MonthlyCash)));
        RuleFor(x => x.MonthlyCash).Must(rows => rows == null || rows.All(row => row != null) &&
            rows.Select(row => row.Month).Distinct().Count() == rows.Length)
            .WithMessage(_ => Application.Common.Constants.MessageConstants.ProjectDossier.CashMonthDuplicate);
        RuleForEach(x => x.MonthlyCash!).SetValidator(new ProjectPhaseCashMonthValidator()).When(x => x.MonthlyCash != null);
        RuleFor(x => x).Must(x => !x.Specifies(nameof(x.MonthlyCash)) ||
            !x.Specifies(nameof(x.ReceivedAmount)) && !x.Specifies(nameof(x.PaidAmount)))
            .WithMessage(_ => Application.Common.Constants.MessageConstants.ProjectDossier.CashMonthTotalsReadOnly);
        RuleFor(x => x.Notes).ProjectText(2000);
    }
}
internal class ProjectPhaseStateValidator : AbstractValidator<ProjectPhase>
{
    public ProjectPhaseStateValidator(DateOnly today)
    {
        RuleFor(x => x.ActualEndDate).GreaterThanOrEqualTo(x => x.ActualStartDate).When(x => x.ActualStartDate.HasValue && x.ActualEndDate.HasValue);
        RuleFor(x => x.AcceptedDate).GreaterThanOrEqualTo(x => x.ActualEndDate ?? x.ActualStartDate).When(x => x.AcceptedDate.HasValue && (x.ActualEndDate.HasValue || x.ActualStartDate.HasValue));
        RuleFor(x => x.ActualStartDate).LessThanOrEqualTo(today);
        RuleFor(x => x.ActualEndDate).LessThanOrEqualTo(today);
        RuleFor(x => x.AcceptedDate).LessThanOrEqualTo(today);
    }
}
