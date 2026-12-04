namespace Domain.Entities.Business;

public sealed record ProjectContractTerms(decimal? ContractValue, decimal? TaxAmount, string Currency,
    DateOnly? ExpiryDate, string? PaymentTerms, DateOnly AsOfDate)
{
    public static ProjectContractTerms Resolve(ProjectContract contract, DateOnly date)
    {
        var rows = contract.ValueReports.Where(v => v.ReportDate <= date)
            .OrderByDescending(v => v.ReportDate).ThenByDescending(v => v.RecordedAt).ThenByDescending(v => v.Id).ToList();
        var value = rows.FirstOrDefault(v => v.ChangedFields.Contains(nameof(v.ContractValue)));
        var tax = rows.FirstOrDefault(v => v.ChangedFields.Contains(nameof(v.TaxAmount)));
        return new(value?.ContractValue, tax?.TaxAmount, contract.Currency, contract.ExpiryDate, contract.PaymentTerms, date);
    }
}
