using Domain.Enums;

namespace Domain.Entities.Business;

public class ProjectContractAddendumPhase
{
    public ulong ProjectId { get; set; }
    public ulong AddendumId { get; set; }
    public ulong PhaseId { get; set; }
    public string? Notes { get; set; }
    public ProjectContractAddendum Addendum { get; set; } = null!;
}

public class ProjectSowVersionPhase
{
    public ulong ProjectId { get; set; }
    public ulong SowVersionId { get; set; }
    public ulong PhaseId { get; set; }
    public string? Notes { get; set; }
    public ProjectSowVersion SowVersion { get; set; } = null!;
}

public class ProjectAcceptancePhase
{
    public ulong ProjectId { get; set; }
    public ulong AcceptanceId { get; set; }
    public ulong PhaseId { get; set; }
    public string AcceptedContent { get; set; } = "";
    public ProjectAcceptanceValueKind ValueKind { get; set; }
    public decimal? AcceptedValue { get; set; }
    public bool CompletesPhaseScope { get; set; }
    public string? RemainingIssues { get; set; }
    public DateOnly? IssueDueDate { get; set; }
    public ProjectAcceptance Acceptance { get; set; } = null!;
    public IList<ProjectAcceptancePhaseSow> Sows { get; set; } = [];
}

public class ProjectAcceptancePhaseSow
{
    public ulong ProjectId { get; set; }
    public ulong AcceptanceId { get; set; }
    public ulong PhaseId { get; set; }
    public ulong SowVersionId { get; set; }
    public ProjectAcceptancePhase AcceptancePhase { get; set; } = null!;
}

public class ProjectAcceptanceAddendum
{
    public ulong ProjectId { get; set; }
    public ulong AcceptanceId { get; set; }
    public ulong AddendumId { get; set; }
    public ProjectAcceptance Acceptance { get; set; } = null!;
}
