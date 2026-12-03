using Domain.Enums;
using System.Text.Json.Serialization;

namespace Application.Handlers.Projects.DTOs;

public class ProjectAddendumResponse
{
    public ulong Id { get; set; }
    public long ProjectRevision { get; set; }
    public string DisplayStatus { get; set; } = "";
    public bool MissingSignedCopy { get; set; }
    public DateTime? CreatedAt { get; set; }
    public DateTime? UpdatedAt { get; set; }
    public ulong ProjectId { get; set; }
    public string? Number { get; set; }
    public string Name { get; set; } = "";
    public string? Summary { get; set; }
    public ulong? OwnerUserId { get; set; }
    public ProjectDocumentStatus Status { get; set; }
    public DateOnly? SignedDate { get; set; }
    public DateOnly? EffectiveDate { get; set; }
    public int ApplicationOrder { get; set; }
    public bool AffectsScope { get; set; }
    public bool AffectsValue { get; set; }
    public bool AffectsTax { get; set; }
    public bool AffectsSchedule { get; set; }
    public bool AffectsPaymentTerms { get; set; }
    public bool AffectsOther { get; set; }
    public string ChangeSummary { get; set; } = "";
    [JsonNumberHandling(JsonNumberHandling.WriteAsString)]
    public decimal ValueDelta { get; set; }
    [JsonNumberHandling(JsonNumberHandling.WriteAsString)]
    public decimal? TaxDelta { get; set; }
    public DateOnly? NewExpiryDate { get; set; }
    public string? NewPaymentTerms { get; set; }
    public ProjectDocumentScope AffectedScope { get; set; }
    public ulong? ReplacesAddendumId { get; set; }
    public string? OurSignerName { get; set; }
    public string? OurSignerTitle { get; set; }
    public string? CustomerSignerName { get; set; }
    public string? CustomerSignerTitle { get; set; }
    public string? MissingSignedCopyReason { get; set; }
    public ulong? ConfirmedByUserId { get; set; }
    public DateTime? ConfirmedAt { get; set; }
    public string? VoidReason { get; set; }
    public ulong? VoidedByUserId { get; set; }
    public DateTime? VoidedAt { get; set; }
    public List<ProjectDocumentFileResponse> Files { get; set; } = [];
    public List<ProjectDocumentPhaseRequest> Phases { get; set; } = [];
}

public class ProjectSowVersionResponse
{
    public ulong Id { get; set; }
    public long ProjectRevision { get; set; }
    public string DisplayStatus { get; set; } = "";
    public bool MissingSignedCopy { get; set; }
    public DateTime? CreatedAt { get; set; }
    public DateTime? UpdatedAt { get; set; }
    public ulong ProjectId { get; set; }
    public ulong SowId { get; set; }
    public int VersionNumber { get; set; }
    public ulong? PreviousVersionId { get; set; }
    public ulong? BasisAddendumId { get; set; }
    public string Name { get; set; } = "";
    public string? Summary { get; set; }
    public ulong? OwnerUserId { get; set; }
    public ProjectSowVersionStatus Status { get; set; }
    public string ScopeText { get; set; } = "";
    public string? OutOfScopeText { get; set; }
    public string DeliverablesText { get; set; } = "";
    public string AcceptanceCriteriaText { get; set; } = "";
    public string? CustomerResponsibilitiesText { get; set; }
    public DateOnly? PlannedStartDate { get; set; }
    public DateOnly? PlannedEndDate { get; set; }
    public ProjectConfirmationMethod? ConfirmationMethod { get; set; }
    public DateOnly? ConfirmationDate { get; set; }
    public string? ConfirmationDescription { get; set; }
    public DateOnly? SignedDate { get; set; }
    public string? OurSignerName { get; set; }
    public string? OurSignerTitle { get; set; }
    public string? CustomerSignerName { get; set; }
    public string? CustomerSignerTitle { get; set; }
    public string? MissingSignedCopyReason { get; set; }
    public ulong? ConfirmedByUserId { get; set; }
    public DateTime? ConfirmedAt { get; set; }
    public string? VoidReason { get; set; }
    public ulong? VoidedByUserId { get; set; }
    public DateTime? VoidedAt { get; set; }
    public List<ProjectDocumentFileResponse> Files { get; set; } = [];
    public List<ProjectDocumentPhaseRequest> Phases { get; set; } = [];
}

public class ProjectAcceptanceResponse
{
    public ulong Id { get; set; }
    public long ProjectRevision { get; set; }
    public string DisplayStatus { get; set; } = "";
    public bool MissingSignedCopy { get; set; }
    public DateTime? CreatedAt { get; set; }
    public DateTime? UpdatedAt { get; set; }
    public ulong ProjectId { get; set; }
    public string? Number { get; set; }
    public string Name { get; set; } = "";
    public string? Summary { get; set; }
    public ulong? OwnerUserId { get; set; }
    public ProjectDocumentStatus Status { get; set; }
    public DateOnly? AcceptanceDate { get; set; }
    public DateOnly? SignedDate { get; set; }
    public string ResultSummary { get; set; } = "";
    public string? OpenIssues { get; set; }
    [JsonNumberHandling(JsonNumberHandling.WriteAsString)]
    public decimal? ReportedCumulativeAmount { get; set; }
    public string Currency { get; set; } = "";
    public ulong? ReplacesAcceptanceId { get; set; }
    public string? OurSignerName { get; set; }
    public string? OurSignerTitle { get; set; }
    public string? CustomerSignerName { get; set; }
    public string? CustomerSignerTitle { get; set; }
    public string? MissingSignedCopyReason { get; set; }
    public ulong? ConfirmedByUserId { get; set; }
    public DateTime? ConfirmedAt { get; set; }
    public string? VoidReason { get; set; }
    public ulong? VoidedByUserId { get; set; }
    public DateTime? VoidedAt { get; set; }
    public List<ProjectDocumentFileResponse> Files { get; set; } = [];
    public List<ProjectAcceptancePhaseResponse> Phases { get; set; } = [];
    public List<ulong> BasisAddendumIds { get; set; } = [];
    [JsonNumberHandling(JsonNumberHandling.WriteAsString)] public decimal AcceptedValueThisTime { get; set; }
    public bool IsCurrent { get; set; }
}

public class ProjectSowResponse
{
    public ulong Id { get; set; }
    public ulong ProjectId { get; set; }
    public long ProjectRevision { get; set; }
    public string? Number { get; set; }
    public ulong? CurrentVersionId { get; set; }
    public List<ProjectSowVersionResponse> Versions { get; set; } = [];
}
public class ProjectAcceptancePhaseResponse : ProjectAcceptancePhaseWriteRequest { }
public record ProjectDocumentFileResponse(ulong FileAttachmentId, ProjectDocumentFileRole FileRole, string? Caption,
    string FileName, long Size, string? ContentType, ulong AttachedByUserId, DateTime AttachedAt, string DownloadUrl);
public record ProjectDossierMutationResponse(ulong Id, long ProjectRevision, string Status, object? Details = null);
public record ProjectDossierPreviewResponse(long ProjectRevision, bool CanConfirm, object? Before, object? After,
    List<string> Blockers, List<string> Warnings);
public class ProjectDossierListFilter
{
    public string? Q { get; set; }
    public string? Status { get; set; }
    public ulong? PhaseId { get; set; }
    public DateOnly? FromDate { get; set; }
    public DateOnly? ToDate { get; set; }
    public bool? MissingSignedCopy { get; set; }
    public int Page { get; set; } = 1;
    public int PageSize { get; set; } = 10;
}
