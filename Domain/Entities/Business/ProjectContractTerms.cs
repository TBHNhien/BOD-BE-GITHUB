using Domain.Enums;

namespace Domain.Entities.Business;

public sealed record ProjectContractTerms(decimal ContractValue, decimal? TaxAmount, string Currency,
    DateOnly? ExpiryDate, string? PaymentTerms, DateOnly AsOfDate, ulong[] AppliedAddendumIds)
{
    public static ProjectContractTerms Resolve(ProjectContract contract, IEnumerable<ProjectContractAddendum> addenda, DateOnly date)
    {
        var eligible = addenda.Where(a => a.DeletedAt == null && a.Status == ProjectDocumentStatus.SIGNED &&
            a.EffectiveDate <= date).ToList();
        var replaced = eligible.Where(a => a.ReplacesAddendumId.HasValue).Select(a => a.ReplacesAddendumId!.Value).ToHashSet();
        var applied = eligible.Where(a => !replaced.Contains(a.Id)).OrderBy(a => a.EffectiveDate).ThenBy(a => a.ApplicationOrder).ToList();
        var value = contract.ContractValue + applied.Sum(a => a.ValueDelta);
        decimal? tax = contract.TaxAmount;
        var expiry = contract.ExpiryDate;
        var payment = contract.PaymentTerms;
        foreach (var a in applied)
        {
            if (a.AffectsTax) tax += a.TaxDelta;
            if (a.AffectsSchedule && a.NewExpiryDate.HasValue) expiry = a.NewExpiryDate;
            if (a.AffectsPaymentTerms) payment = a.NewPaymentTerms;
        }
        return new(value, tax, contract.Currency, expiry, payment, date, applied.Select(a => a.Id).ToArray());
    }

    public bool IsContractValid(ProjectContract contract) =>
        contract.Status is ProjectContractStatus.SIGNED or ProjectContractStatus.EFFECTIVE &&
        contract.SignedDate is { } signed && signed <= AsOfDate &&
        (ExpiryDate == null || ExpiryDate >= AsOfDate) &&
        (contract.EffectiveDate == null || contract.EffectiveDate >= signed) &&
        (contract.Status != ProjectContractStatus.EFFECTIVE || contract.EffectiveDate is { } effective && effective <= AsOfDate);
}
