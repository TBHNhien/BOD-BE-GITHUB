using System.Text.Json.Serialization;
using Domain.Entities.Business;
using Domain.Enums;

namespace Application.Handlers.Projects.DTOs;

public record ProjectContractSummaryResponse(
    string ContractNumber,
    string Name,
    [property: JsonNumberHandling(JsonNumberHandling.WriteAsString)] decimal ContractValue,
    [property: JsonNumberHandling(JsonNumberHandling.WriteAsString)] decimal? TaxAmount,
    string Currency,
    ProjectContractStatus Status)
{
    [JsonNumberHandling(JsonNumberHandling.WriteAsString)]
    public decimal? TotalValue => ContractValue + TaxAmount;
}

public record ProjectContractResponse(
    ulong ProjectId,
    string ContractNumber,
    string Name,
    string? Description,
    decimal ContractValue,
    decimal? TaxAmount,
    string Currency,
    DateOnly? SignedDate,
    DateOnly? EffectiveDate,
    DateOnly? ExpiryDate,
    ProjectContractStatus Status,
    string? PaymentTerms,
    string? Notes,
    DateTime? CreatedAt,
    DateTime? UpdatedAt)
    : ProjectContractSummaryResponse(ContractNumber, Name, ContractValue, TaxAmount, Currency, Status)
{
    public static ProjectContractResponse From(ProjectContract contract) => new(
        contract.Id, contract.ContractNumber, contract.Name, contract.Description, contract.ContractValue,
        contract.TaxAmount, contract.Currency, contract.SignedDate, contract.EffectiveDate, contract.ExpiryDate,
        contract.Status, contract.PaymentTerms, contract.Notes, contract.CreatedAt, contract.LastModifiedAt);
}
