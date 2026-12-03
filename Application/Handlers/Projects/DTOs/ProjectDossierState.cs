using Domain.Entities.Business;

namespace Application.Handlers.Projects.DTOs;

public sealed class ProjectDossierState
{
    public required Project Project { get; init; }
    public ProjectContract? Contract { get; init; }
    public List<ProjectPhase> Phases { get; init; } = [];
    public List<ProjectContractAddendum> Addenda { get; init; } = [];
    public List<ProjectSow> Sows { get; init; } = [];
    public List<ProjectAcceptance> Acceptances { get; init; } = [];
    public Dictionary<ulong, ProjectPhaseFinance> LatestPhaseFinances { get; init; } = [];
    public ProjectFinance? LatestFinance { get; init; }
}
