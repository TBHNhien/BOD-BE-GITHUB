using Domain.Entities.Business;
using Domain.Enums;
namespace Application.Handlers.Projects.DTOs;

public record ProjectContractSummaryResponse(string ContractNumber, string Name, decimal? ContractValue,
    decimal? TaxAmount, string Currency, ProjectContractStatus Status)
{
    public decimal? TotalValue => ContractValue + TaxAmount;
}
public record ProjectContractResponse(ulong ProjectId, string ContractNumber, string Name, string? Description,
    decimal? ContractValue, decimal? TaxAmount, string Currency, DateOnly? SignedDate, DateOnly? EffectiveDate,
    DateOnly? ExpiryDate, ProjectContractStatus Status, string? PaymentTerms, string? Notes, DateTime? CreatedAt, DateTime? UpdatedAt)
    : ProjectContractSummaryResponse(ContractNumber, Name, ContractValue, TaxAmount, Currency, Status)
{
    public long ProjectRevision { get; init; }
    public DateOnly TermsAsOfDate { get; init; }
    public static ProjectContractResponse From(ProjectContract c) => new(c.Id, c.ContractNumber, c.Name, c.Description,
        c.ContractValue, c.TaxAmount, c.Currency, c.SignedDate, c.EffectiveDate, c.ExpiryDate, c.Status,
        c.PaymentTerms, c.Notes, c.CreatedAt, c.LastModifiedAt)
    {
        ProjectRevision = c.Project?.Revision ?? 0,
        TermsAsOfDate = DateOnly.FromDateTime(DateTime.UtcNow.AddHours(7))
    };
}
