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
    public string? PaymentStatus { get; set => field = Track(value?.Trim()); }
    public decimal? ContractValue { get; set => field = Track(value); }
    public decimal? TaxAmount { get; set => field = Track(value); }
    public decimal? ReceivedAmount { get; set => field = Track(value); }
    public DateOnly? ActualStartDate { get; set => field = Track(value); }
    public DateOnly? ActualEndDate { get; set => field = Track(value); }
    public DateOnly? AcceptedDate { get; set => field = Track(value); }
    public string? Notes { get; set => field = Track(value?.Trim()); }
    // Accepted for older clients. All phase writes now use the regular phase type.
    public bool? IsGeneralFinance { get; set; }
    internal bool Specifies(string name) => specified.Contains(name);
    private T Track<T>(T value, [CallerMemberName] string name = "") { specified.Add(name); return value; }
    internal ProjectFinanceUpdateRequest? FinanceUpdate()
    {
        var r = new ProjectFinanceUpdateRequest { ExpectedProjectRevision = ExpectedProjectRevision, Notes = Notes };
        if (Specifies(nameof(ReceivedAmount))) r.ReceivedAmount = ReceivedAmount;
        return r.ChangedFields.Length == 0 ? null : r;
    }
    internal void ApplyTo(ProjectPhase p)
    {
        if (Name != null) p.Name = Name;
        if (Sequence.HasValue) p.Sequence = Sequence.Value;
        if (Status != null) p.Status = Enum.Parse<ProjectPhaseStatus>(Status);
        if (Specifies(nameof(PaymentStatus)))
            p.PaymentStatus = PaymentStatus == null ? null : Enum.Parse<ProjectPhasePaymentStatus>(PaymentStatus);
        if (Specifies(nameof(ContractValue))) p.AllocatedValue = ContractValue;
        if (Specifies(nameof(TaxAmount))) p.TaxAmount = TaxAmount;
        if (Specifies(nameof(ActualStartDate))) p.ActualStartDate = ActualStartDate;
        if (Specifies(nameof(ActualEndDate))) p.ActualEndDate = ActualEndDate;
        if (Specifies(nameof(AcceptedDate))) p.AcceptedDate = AcceptedDate;
        if (Specifies(nameof(Notes))) p.Notes = Notes;
        p.IsGeneralFinance = false;
    }
}
internal class ProjectPhaseRequestValidator : AbstractValidator<ProjectPhaseRequest>
{
    public ProjectPhaseRequestValidator(bool creating)
    {
        RuleFor(x => x.ExpectedProjectRevision).GreaterThanOrEqualTo(0);
        RuleFor(x => x.Name).NotEmpty().ProjectText(200).When(x => creating || x.Specifies(nameof(x.Name)));
        RuleFor(x => x.Sequence).NotNull().GreaterThan(0).When(x => x.Specifies(nameof(x.Sequence)));
        RuleFor(x => x.Status).NotEmpty().Must(s => ProjectPhaseStatuses.Editable.Contains(s)).When(x => x.Specifies(nameof(x.Status)));
        RuleFor(x => x.PaymentStatus).IsEnumName(typeof(ProjectPhasePaymentStatus), caseSensitive: true)
            .When(x => x.PaymentStatus != null);
        RuleFor(x => x.ContractValue).ProjectAmount(); RuleFor(x => x.TaxAmount).ProjectAmount();
        RuleFor(x => x.ReceivedAmount).ProjectAmount();
        RuleFor(x => x.Notes).ProjectText(2000);
    }
}
internal class ProjectPhaseStateValidator : AbstractValidator<ProjectPhase>
{
    public ProjectPhaseStateValidator(DateOnly today)
    {
        RuleFor(x => x.ActualEndDate).GreaterThanOrEqualTo(x => x.ActualStartDate).When(x => x.ActualStartDate.HasValue && x.ActualEndDate.HasValue);
        RuleFor(x => x.AcceptedDate).LessThanOrEqualTo(today);
    }
}
