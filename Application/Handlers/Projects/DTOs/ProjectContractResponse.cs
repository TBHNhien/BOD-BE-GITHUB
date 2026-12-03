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
    public decimal BaselineContractValue { get; init; }
    [JsonNumberHandling(JsonNumberHandling.WriteAsString)]
    public decimal AddendumValueDelta => ContractValue - BaselineContractValue;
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
    public long ProjectRevision { get; init; }
    public DateOnly TermsAsOfDate { get; init; }
    public ulong[] AppliedAddendumIds { get; init; } = [];
    public ulong? OwnerUserId { get; init; }
    public string? MissingSignedCopyReason { get; init; }
    public bool MissingSignedCopy => Status != ProjectContractStatus.DRAFT && !Files.Any(f => f.FileRole == ProjectDocumentFileRole.SIGNED_COPY);
    public string? OurSignerName { get; init; }
    public string? OurSignerTitle { get; init; }
    public string? CustomerSignerName { get; init; }
    public string? CustomerSignerTitle { get; init; }
    public List<ProjectDocumentFileResponse> Files { get; init; } = [];
    public static ProjectContractResponse From(ProjectContract contract)
    {
        var terms = ProjectContractTerms.Resolve(contract, contract.Addenda, DateOnly.FromDateTime(DateTime.UtcNow.AddHours(7)));
        return new(contract.Id, contract.ContractNumber, contract.Name, contract.Description, terms.ContractValue,
            terms.TaxAmount, contract.Currency, contract.SignedDate, contract.EffectiveDate, terms.ExpiryDate,
            contract.Status, terms.PaymentTerms, contract.Notes, contract.CreatedAt, contract.LastModifiedAt)
        {
            BaselineContractValue = contract.ContractValue, ProjectRevision = contract.Project?.Revision ?? 0,
            TermsAsOfDate = terms.AsOfDate, AppliedAddendumIds = terms.AppliedAddendumIds, OwnerUserId = contract.OwnerUserId,
            MissingSignedCopyReason = contract.MissingSignedCopyReason, OurSignerName = contract.OurSignerName,
            OurSignerTitle = contract.OurSignerTitle, CustomerSignerName = contract.CustomerSignerName,
            CustomerSignerTitle = contract.CustomerSignerTitle,
            Files = contract.Files.Select(f => Services.ProjectDossierMapper.File(contract.Id, f.File, f.FileRole, f.Caption, f.AttachedByUserId, f.AttachedAt)).ToList()
        };
    }
}
