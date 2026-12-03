using System.Runtime.CompilerServices;
using System.Text.Json.Serialization;
using Domain.Enums;

namespace Application.Handlers.Projects.DTOs;

public class ProjectDossierMutation
{
    public string? Reason { get; set; }
    [JsonIgnore] public ulong ProjectId { get; set; }
    public long ExpectedProjectRevision { get; set; }
}

public class ProjectDocumentMetadataRequest : ProjectDossierMutation
{
    private readonly HashSet<string> _specified = [];
    internal bool Specifies(string name) => _specified.Contains(name);
    protected T Track<T>(T value, [CallerMemberName] string name = "") { _specified.Add(name); return value; }
    public string? Number { get; set => field = Track(value); }
    public string Name { get; set => field = Track(value); } = "";
    public string? Summary { get; set => field = Track(value); }
    public ulong? OwnerUserId { get; set => field = Track(value); }
    public string? OurSignerName { get; set => field = Track(value); }
    public string? OurSignerTitle { get; set => field = Track(value); }
    public string? CustomerSignerName { get; set => field = Track(value); }
    public string? CustomerSignerTitle { get; set => field = Track(value); }
}

public record ProjectDocumentPhaseRequest(ulong PhaseId, string? Notes);

public class ProjectAddendumWriteRequest : ProjectDocumentMetadataRequest
{
    [JsonIgnore] public ulong? AddendumId { get; set; }
    public bool AffectsScope { get; set => field = Track(value); }
    public bool AffectsValue { get; set => field = Track(value); }
    public bool AffectsTax { get; set => field = Track(value); }
    public bool AffectsSchedule { get; set => field = Track(value); }
    public bool AffectsPaymentTerms { get; set => field = Track(value); }
    public bool AffectsOther { get; set => field = Track(value); }
    public string ChangeSummary { get; set => field = Track(value); } = "";
    public decimal ValueDelta { get; set => field = Track(value); }
    public decimal? TaxDelta { get; set => field = Track(value); }
    public DateOnly? EffectiveDate { get; set => field = Track(value); }
    public DateOnly? NewExpiryDate { get; set => field = Track(value); }
    public string? NewPaymentTerms { get; set => field = Track(value); }
    public ProjectDocumentScope AffectedScope { get; set => field = Track(value); }
    public List<ProjectDocumentPhaseRequest> Phases { get; set => field = Track(value); } = [];
}

public class ProjectSowWriteRequest : ProjectDocumentMetadataRequest
{
    [JsonIgnore] public ulong? SowId { get; set; }
    [JsonIgnore] public ulong? VersionId { get; set; }
    public string ScopeText { get; set => field = Track(value); } = "";
    public string? OutOfScopeText { get; set => field = Track(value); }
    public string DeliverablesText { get; set => field = Track(value); } = "";
    public string AcceptanceCriteriaText { get; set => field = Track(value); } = "";
    public string? CustomerResponsibilitiesText { get; set => field = Track(value); }
    public DateOnly? PlannedStartDate { get; set => field = Track(value); }
    public DateOnly? PlannedEndDate { get; set => field = Track(value); }
    public ulong? BasisAddendumId { get; set => field = Track(value); }
    public List<ProjectDocumentPhaseRequest> Phases { get; set => field = Track(value); } = [];
}

public class ProjectAcceptancePhaseWriteRequest
{
    public ulong PhaseId { get; set; }
    public string AcceptedContent { get; set; } = "";
    public ProjectAcceptanceValueKind ValueKind { get; set; }
    public decimal? AcceptedValue { get; set; }
    public bool CompletesPhaseScope { get; set; }
    public string? RemainingIssues { get; set; }
    public DateOnly? IssueDueDate { get; set; }
    public List<ulong> SowVersionIds { get; set; } = [];
}

public class ProjectAcceptanceWriteRequest : ProjectDocumentMetadataRequest
{
    [JsonIgnore] public ulong? AcceptanceId { get; set; }
    public DateOnly? AcceptanceDate { get; set => field = Track(value); }
    public string ResultSummary { get; set => field = Track(value); } = "";
    public string? OpenIssues { get; set => field = Track(value); }
    public decimal? ReportedCumulativeAmount { get; set => field = Track(value); }
    public List<ulong> BasisAddendumIds { get; set => field = Track(value); } = [];
    public List<ProjectAcceptancePhaseWriteRequest> Phases { get; set => field = Track(value); } = [];
}

public enum ProjectDocumentOperation { SUBMIT, RETURN_TO_DRAFT, SIGN, CONFIRM, CANCEL, VOID, REPLACEMENT_DRAFT, DELETE }

public class ProjectDocumentActionRequest : ProjectDossierMutation
{
    [JsonIgnore] public ulong DocumentId { get; set; }
    [JsonIgnore] public ulong? SowId { get; set; }
    [JsonIgnore] public ProjectDocumentOperation Operation { get; set; }
    [JsonIgnore] public bool Preview { get; set; }
    public DateOnly? SignedDate { get; set; }
    public ProjectConfirmationMethod? ConfirmationMethod { get; set; }
    public DateOnly? ConfirmationDate { get; set; }
    public string? ConfirmationDescription { get; set; }
    public string? MissingSignedCopyReason { get; set; }
    public List<ulong> ReopenPhaseIds { get; set; } = [];
    public bool ReopenProject { get; set; }
    public List<ProjectAllocationItem>? Allocations { get; set; }
}

public record ProjectAllocationItem(ulong PhaseId, decimal? AllocatedValue);

public class ProjectAllocationsRequest : ProjectDossierMutation
{
    public List<ProjectAllocationItem> Items { get; set; } = [];
}

[JsonUnmappedMemberHandling(JsonUnmappedMemberHandling.Disallow)]
public class ProjectFinanceUpdateRequest : ProjectDossierMutation
{
    private readonly HashSet<string> _specified = [];
    [JsonIgnore] public ulong PhaseId { get; set; }
    public decimal? BudgetCost { get; set => field = Track(value); }
    public decimal? ActualCostCumulative { get; set => field = Track(value); }
    public decimal? EstimatedRemainingCost { get; set => field = Track(value); }
    public decimal? RecognizedRevenueCumulative { get; set => field = Track(value); }
    public decimal? ReceivedAmountCumulative { get; set => field = Track(value); }
    public decimal? PaidCostCumulative { get; set => field = Track(value); }
    public DateOnly? ExpectedPaymentDate { get; set => field = Track(value); }
    public decimal? ExpectedPaymentAmount { get; set => field = Track(value); }
    public string? ExpectedPaymentCondition { get; set => field = Track(value); }
    public string? Notes { get; set; }
    internal bool Specifies(string name) => _specified.Contains(name);
    internal int SpecifiedCount => _specified.Count;
    private T Track<T>(T value, [CallerMemberName] string name = "") { _specified.Add(name); return value; }
}

public class ProjectPhaseAcceptanceRequest : ProjectDossierMutation
{
    [JsonIgnore] public ulong PhaseId { get; set; }
    [JsonIgnore] public bool Reopen { get; set; }
    public ulong AcceptanceId { get; set; }
}

public enum ProjectDocumentKind { CONTRACT, ADDENDUM, SOW_VERSION, ACCEPTANCE }

public class ProjectDocumentFileRequest : ProjectDossierMutation
{
    [JsonIgnore] public ProjectDocumentKind Kind { get; set; }
    [JsonIgnore] public ulong DocumentId { get; set; }
    [JsonIgnore] public ulong? SowId { get; set; }
    [JsonIgnore] public ulong FileId { get; set; }
    [JsonIgnore] public bool Remove { get; set; }
    public ProjectDocumentFileRole FileRole { get; set; }
    public string? Caption { get; set; }
}

public class ProjectContractActionRequest : ProjectDossierMutation
{
    private readonly HashSet<string> _specified = [];
    internal bool Specifies(string name) => _specified.Contains(name);
    private T Track<T>(T value, [CallerMemberName] string name = "") { _specified.Add(name); return value; }
    [JsonIgnore] public bool Correct { get; set; }
    public DateOnly? SignedDate { get; set => field = Track(value); }
    public DateOnly? EffectiveDate { get; set => field = Track(value); }
    public DateOnly? ExpiryDate { get; set => field = Track(value); }
    public ProjectContractStatus? Status { get; set => field = Track(value); }
    public decimal? ContractValue { get; set => field = Track(value); }
    public decimal? TaxAmount { get; set => field = Track(value); }
    public string? ContractNumber { get; set => field = Track(value); }
    public string? Name { get; set => field = Track(value); }
    public string? PaymentTerms { get; set => field = Track(value); }
    public string? OurSignerName { get; set => field = Track(value); }
    public string? OurSignerTitle { get; set => field = Track(value); }
    public string? CustomerSignerName { get; set => field = Track(value); }
    public string? CustomerSignerTitle { get; set => field = Track(value); }
    public string? MissingSignedCopyReason { get; set => field = Track(value); }
}
