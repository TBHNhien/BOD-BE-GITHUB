using Application.Common.Constants;
using Domain.Entities.Business;
using Domain.Enums;
using FluentValidation;

namespace Application.Handlers.Projects.DTOs;

public class ProjectContractRequest
{
    public ulong? OwnerUserId { get; set; }
    public string ContractNumber { get; set => field = value?.Trim() ?? ""; } = "";
    public string Name { get; set => field = value?.Trim() ?? ""; } = "";
    public string? Description { get; set => field = value?.Trim(); }
    public decimal? ContractValue { get; set; }
    public decimal? TaxAmount { get; set; }
    public string Currency { get; set => field = value?.Trim().ToUpperInvariant() ?? ""; } = "VND";
    public DateOnly? SignedDate { get; set; }
    public DateOnly? EffectiveDate { get; set; }
    public DateOnly? ExpiryDate { get; set; }
    public string Status { get; set => field = value?.Trim() ?? ""; } = "";
    public string? PaymentTerms { get; set => field = value?.Trim(); }
    public string? Notes { get; set => field = value?.Trim(); }

    internal void ApplyTo(ProjectContract contract)
    {
        contract.ContractNumber = ContractNumber;
        contract.OwnerUserId = OwnerUserId;
        contract.Name = Name;
        contract.Description = Description;
        contract.ContractValue = ContractValue!.Value;
        contract.TaxAmount = TaxAmount;
        contract.Currency = Currency;
        contract.SignedDate = SignedDate;
        contract.EffectiveDate = EffectiveDate;
        contract.ExpiryDate = ExpiryDate;
        contract.Status = Enum.Parse<ProjectContractStatus>(Status);
        contract.PaymentTerms = PaymentTerms;
        contract.Notes = Notes;
    }
}

internal class ProjectContractRequestValidator : AbstractValidator<ProjectContractRequest>
{
    public ProjectContractRequestValidator()
    {
        RuleFor(x => x.ContractNumber).NotEmpty().ProjectText(100);
        RuleFor(x => x.Name).NotEmpty().ProjectText(200);
        RuleFor(x => x.Description).ProjectText(2000);
        RuleFor(x => x.ContractValue).NotNull().ProjectAmount();
        RuleFor(x => x.TaxAmount).ProjectAmount();
        RuleFor(x => x.Currency).Matches("^[A-Z]{3}$");
        RuleFor(x => x.Status).NotEmpty().IsEnumName(typeof(ProjectContractStatus), caseSensitive: true);
        RuleFor(x => x.SignedDate).NotNull().When(x => x.Status != nameof(ProjectContractStatus.DRAFT))
            .WithMessage(_ => MessageConstants.Project.ContractSignedDateRequired);
        RuleFor(x => x.EffectiveDate).NotNull().When(x => x.Status == nameof(ProjectContractStatus.EFFECTIVE));
        RuleFor(x => x.EffectiveDate).GreaterThanOrEqualTo(x => x.SignedDate)
            .When(x => x.SignedDate.HasValue && x.EffectiveDate.HasValue);
        RuleFor(x => x.ExpiryDate).GreaterThanOrEqualTo(x => x.EffectiveDate ?? x.SignedDate)
            .When(x => x.ExpiryDate.HasValue && (x.EffectiveDate.HasValue || x.SignedDate.HasValue));
        RuleFor(x => x.PaymentTerms).ProjectText(2000);
        RuleFor(x => x.Notes).ProjectText(2000);
    }
}
