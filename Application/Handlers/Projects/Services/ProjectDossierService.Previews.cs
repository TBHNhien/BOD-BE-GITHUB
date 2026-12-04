using Application.Common.Constants;
using Application.Handlers.Projects.DTOs;
using Domain.Exceptions;

namespace Application.Handlers.Projects.Services;

public partial class ProjectDossierService
{
    public async Task<ProjectDossierPreviewResponse> PreviewAddendumAsync(ProjectDocumentActionRequest r, CancellationToken ct)
    {
        var s = await dossier.LoadAsync(r.ProjectId, false, ct) ?? throw Missing(MessageConstants.ProjectDossier.ProjectNotFound);
        CheckRevision(s, r.ExpectedProjectRevision);
        var before = Terms(s); var blockers = new List<string>(); var warnings = new List<string>();
        try
        {
            ReopenProjectForChange(s, r); RequireOpenProject(s);
            PrepareAddendumSignature(s, Addendum(s, r.DocumentId), r, currentUser.UserId ?? 0);
            if (r.Allocations != null) ValidateAllocationPreview(s, r.Allocations);
            else if (s.LatestPhaseFinances.Values.Sum(f => f.AllocatedValue ?? 0) > Terms(s).ContractValue)
                blockers.Add(MessageConstants.ProjectDossier.ReallocationRequired);
            if (Addendum(s, r.DocumentId).EffectiveDate > Today) warnings.Add(MessageConstants.ProjectDossier.AddendumNotEffectiveWarning);
        }
        catch (ProjectDossierException e) { blockers.Add(e.Message); }
        return new(s.Project.Revision, blockers.Count == 0, before, Terms(s), blockers, warnings);
    }

    public async Task<ProjectDossierPreviewResponse> PreviewAcceptanceAsync(ProjectDocumentActionRequest r, CancellationToken ct)
    {
        var s = await dossier.LoadAsync(r.ProjectId, false, ct) ?? throw Missing(MessageConstants.ProjectDossier.ProjectNotFound);
        CheckRevision(s, r.ExpectedProjectRevision);
        var before = s.Phases.Select(p => new { phaseId = p.Id, acceptedAmount = Accepted(s, p.Id) }).ToArray();
        var blockers = new List<string>();
        try
        {
            var a = Acceptance(s, r.DocumentId);
            if (a.ReplacesAcceptanceId.HasValue) ReopenInvalidatedCompletions(s, Acceptance(s, a.ReplacesAcceptanceId.Value), r);
            PrepareAcceptanceSignature(s, a, r, currentUser.UserId ?? 0);
        }
        catch (ProjectDossierException e) { blockers.Add(e.Message); }
        var after = s.Phases.Select(p => new { phaseId = p.Id, acceptedAmount = Accepted(s, p.Id) }).ToArray();
        return new(s.Project.Revision, blockers.Count == 0, before, after, blockers, []);
    }

    private void ValidateAllocationPreview(ProjectDossierState s, List<ProjectAllocationItem> items)
    {
        var relevant = s.Phases.Where(p => p.Status != Domain.Enums.ProjectPhaseStatus.CANCELLED || s.LatestPhaseFinances.ContainsKey(p.Id)).Select(p => p.Id).ToHashSet();
        if (items.Count != items.Select(i => i.PhaseId).Distinct().Count() || !relevant.SetEquals(items.Select(i => i.PhaseId)))
            throw Invalid(MessageConstants.ProjectDossier.AllocationPhasesIncomplete);
        foreach (var item in items)
        {
            Amount(item.AllocatedValue, MessageConstants.ProjectDossier.AllocationLabel);
            if (item.AllocatedValue < Accepted(s, item.PhaseId) || item.AllocatedValue == null && Accepted(s, item.PhaseId) > 0)
                throw Conflict(MessageConstants.ProjectDossier.AllocationLessThanAccepted);
        }
        if (items.Sum(i => i.AllocatedValue ?? 0) > Terms(s).ContractValue) throw Conflict(MessageConstants.ProjectDossier.AllocationExceedsContract);
    }
}
