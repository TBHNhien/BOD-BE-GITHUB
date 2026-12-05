using System.Text.Json.Serialization;
using Domain.Entities.Business;
using Domain.Enums;
using FluentValidation;
namespace Application.Handlers.Projects.DTOs;

[System.Text.Json.Serialization.JsonUnmappedMemberHandling(System.Text.Json.Serialization.JsonUnmappedMemberHandling.Disallow)]
public class ProjectContractRequest
{
    public ulong? OwnerUserId { get; set; }
    public string ContractNumber { get; set => field = value?.Trim() ?? ""; } = "";
    public string Name { get; set => field = value?.Trim() ?? ""; } = "";
    public string? Description { get; set; }
    public decimal? ContractValue { get; set { field = value; ContractValueSpecified = true; } }
    public decimal? TaxAmount { get; set { field = value; TaxAmountSpecified = true; } }
    [JsonIgnore] public bool ContractValueSpecified { get; private set; }
    [JsonIgnore] public bool TaxAmountSpecified { get; private set; }
    public DateOnly? ValueAsOfDate { get; set; }
    public string? Reason { get; set; }
    public string? Currency { get; set => field = value?.Trim().ToUpperInvariant(); }
    public DateOnly? SignedDate { get; set; }
    public DateOnly? EffectiveDate { get; set; }
    public DateOnly? ExpiryDate { get; set; }
    public string? Status { get; set; }
    public string? PaymentTerms { get; set; }
    public string? Notes { get; set; }
    internal void ApplyTo(ProjectContract c)
    {
        c.ContractNumber = ContractNumber; c.Name = Name; c.Description = Description;
        c.OwnerUserId = OwnerUserId; c.SignedDate = SignedDate; c.EffectiveDate = EffectiveDate;
        c.ExpiryDate = ExpiryDate; c.PaymentTerms = PaymentTerms; c.Notes = Notes;
        if (Status != null) c.Status = Enum.Parse<ProjectContractStatus>(Status);
        if (Currency != null) c.Currency = Currency;
    }
}
internal class ProjectContractRequestValidator : AbstractValidator<ProjectContractRequest>
{
    public ProjectContractRequestValidator()
    {
        RuleFor(x => x.ContractNumber).MaximumLength(100); RuleFor(x => x.Name).MaximumLength(200);
        RuleFor(x => x.Description).MaximumLength(2000); RuleFor(x => x.Notes).MaximumLength(2000);
        RuleFor(x => x.PaymentTerms).MaximumLength(2000); RuleFor(x => x.Reason).MaximumLength(2000);
        RuleFor(x => x.ContractValue).ProjectAmount(); RuleFor(x => x.TaxAmount).ProjectAmount();
        RuleFor(x => x.Currency).Matches("^[A-Z]{3}$").When(x => x.Currency != null);
        RuleFor(x => x.Status).IsEnumName(typeof(ProjectContractStatus), true).When(x => x.Status != null);
        RuleFor(x => x.ValueAsOfDate).NotNull().When(x => x.ContractValueSpecified || x.TaxAmountSpecified);
        RuleFor(x => x.EffectiveDate).GreaterThanOrEqualTo(x => x.SignedDate).When(x => x.EffectiveDate.HasValue && x.SignedDate.HasValue);
        RuleFor(x => x.ExpiryDate).GreaterThanOrEqualTo(x => x.EffectiveDate ?? x.SignedDate).When(x => x.ExpiryDate.HasValue && (x.EffectiveDate.HasValue || x.SignedDate.HasValue));
    }
}
