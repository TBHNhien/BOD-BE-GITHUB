using Application.Common.Constants;
using Application.Handlers.Projects.DTOs;
using Domain.Entities.Business;
using Domain.Enums;

namespace Application.Handlers.Projects.Services;

public partial class ProjectDossierService
{
    public Task<ProjectDossierMutationResponse> SaveAcceptanceAsync(ProjectAcceptanceWriteRequest r, CancellationToken ct) =>
        ExecuteAsync(r, async (s, actor, token) =>
        {
            var contract = Contract(s);
            var a = r.AcceptanceId.HasValue ? Acceptance(s, r.AcceptanceId.Value) : new ProjectAcceptance { ProjectId = s.Project.Id, Currency = contract.Currency };
            Draft(a.Status); Patch(r, a);
            await CheckOwnerAsync(a.OwnerUserId, token);
            await CheckNumberAsync(ProjectDocumentKind.ACCEPTANCE, s, a.Number, r.AcceptanceId, token);
            if (r.Specifies(nameof(r.Phases)))
            {
                foreach (var old in a.Phases.Where(p => !r.Phases.Any(n => n.PhaseId == p.PhaseId)).ToList())
                {
                    foreach (var link in old.Sows.ToList()) dossier.RemoveAcceptancePhaseSow(link);
                    dossier.RemoveAcceptancePhase(old); a.Phases.Remove(old);
                }
                foreach (var p in r.Phases)
                {
                    Phase(s, p.PhaseId);
                    var line = a.Phases.SingleOrDefault(x => x.PhaseId == p.PhaseId);
                    if (line == null) { line = new() { ProjectId = s.Project.Id, PhaseId = p.PhaseId }; a.Phases.Add(line); }
                    line.AcceptedContent = Text(p.AcceptedContent) ?? ""; line.ValueKind = p.ValueKind;
                    line.AcceptedValue = p.AcceptedValue; line.CompletesPhaseScope = p.CompletesPhaseScope;
                    line.RemainingIssues = Text(p.RemainingIssues); line.IssueDueDate = p.IssueDueDate;
                    foreach (var old in line.Sows.Where(x => !p.SowVersionIds.Contains(x.SowVersionId)).ToList())
                    { dossier.RemoveAcceptancePhaseSow(old); line.Sows.Remove(old); }
                    foreach (var id in p.SowVersionIds)
                    {
                        var v = Version(s, id);
                        if (!v.Phases.Any(x => x.PhaseId == p.PhaseId)) throw Invalid(MessageConstants.ProjectDossier.SowNotLinkedToPhase);
                        if (!line.Sows.Any(x => x.SowVersionId == id)) line.Sows.Add(new() { ProjectId = s.Project.Id, PhaseId = p.PhaseId, SowVersionId = id });
                    }
                }
            }
            if (r.Specifies(nameof(r.BasisAddendumIds)))
            {
                foreach (var old in a.Addenda.Where(x => !r.BasisAddendumIds.Contains(x.AddendumId)).ToList())
                { dossier.RemoveAcceptanceAddendum(old); a.Addenda.Remove(old); }
                foreach (var id in r.BasisAddendumIds)
                {
                    Addendum(s, id);
                    if (!a.Addenda.Any(x => x.AddendumId == id)) a.Addenda.Add(new() { ProjectId = s.Project.Id, AddendumId = id });
                }
            }
            if (!r.AcceptanceId.HasValue) dossier.AddAcceptance(a);
            await dossier.SaveAsync(token);
            return new(a.Id, 0, a.Status.ToString());
        }, ct);

    private void PrepareAcceptanceSignature(ProjectDossierState s, ProjectAcceptance a, ProjectDocumentActionRequest r, ulong actor)
    {
        CanSign(a.Status); CheckNumberRequired(a.Number); SignedDate(r.SignedDate);
        Evidence(a.Files.Any(f => f.FileRole == ProjectDocumentFileRole.SIGNED_COPY), r.MissingSignedCopyReason);
        if (a.AcceptanceDate == null || a.AcceptanceDate > Today || a.AcceptanceDate > r.SignedDate)
            throw Invalid(MessageConstants.ProjectDossier.AcceptanceDateInvalid);
        if (Text(a.Name) == null || Text(a.ResultSummary) == null || a.Phases.Count == 0)
            throw Invalid(MessageConstants.ProjectDossier.AcceptanceContentRequired);
        if (Contract(s).Status is not (ProjectContractStatus.SIGNED or ProjectContractStatus.EFFECTIVE))
            throw Conflict(MessageConstants.ProjectDossier.AcceptanceSignedContractRequired);
        if (a.ReplacesAcceptanceId is { } oldId)
        {
            var old = Acceptance(s, oldId);
            if (old.Status != ProjectDocumentStatus.SIGNED || s.Acceptances.Any(x => x.Id != a.Id && x.ReplacesAcceptanceId == oldId && x.Status == ProjectDocumentStatus.SIGNED))
                throw Conflict(MessageConstants.ProjectDossier.OriginalAcceptanceUnavailable);
            RequireReason(r.Reason);
        }
        foreach (var p in a.Phases)
        {
            var phase = Phase(s, p.PhaseId);
            if (!a.ReplacesAcceptanceId.HasValue && phase.Status is ProjectPhaseStatus.ACCEPTED or ProjectPhaseStatus.CANCELLED)
                throw Conflict(MessageConstants.ProjectDossier.ReopenPhaseForAcceptanceRequired);
            if (phase.ActualStartDate == null || phase.ActualStartDate > a.AcceptanceDate)
                throw Invalid(MessageConstants.ProjectDossier.PhaseStartBeforeAcceptanceRequired);
            if (Text(p.AcceptedContent) == null) throw Invalid(MessageConstants.ProjectDossier.PhaseAcceptedContentRequired);
            if (p.ValueKind == ProjectAcceptanceValueKind.MONETARY && p.AcceptedValue == null ||
                p.ValueKind == ProjectAcceptanceValueKind.TECHNICAL_ONLY && p.AcceptedValue != null)
                throw Invalid(MessageConstants.ProjectDossier.AcceptanceValueKindMismatch);
            Amount(p.AcceptedValue, MessageConstants.ProjectDossier.AcceptedValueLabel);
            if (p.Sows.Count == 0) throw Invalid(MessageConstants.ProjectDossier.PhaseSowRequired);
            foreach (var link in p.Sows)
            {
                var v = Version(s, link.SowVersionId);
                if (v.Status != ProjectSowVersionStatus.CONFIRMED || !v.Phases.Any(x => x.PhaseId == p.PhaseId))
                    throw Conflict(MessageConstants.ProjectDossier.AcceptanceSowInvalid);
            }
        }
        if (a.Addenda.Any(x => Addendum(s, x.AddendumId).Status != ProjectDocumentStatus.SIGNED))
            throw Conflict(MessageConstants.ProjectDossier.BasisAddendumUnsigned);
        a.Status = ProjectDocumentStatus.SIGNED; a.SignedDate = r.SignedDate;
        a.MissingSignedCopyReason = Text(r.MissingSignedCopyReason); a.ConfirmedAt = Now; a.ConfirmedByUserId = actor;
        ValidateTerms(s);
        ValidateAcceptedAllocations(s);
        foreach (var p in a.Phases.Where(x => x.ValueKind == ProjectAcceptanceValueKind.MONETARY))
        {
            if (!s.LatestPhaseFinances.TryGetValue(p.PhaseId, out var f) || f.AllocatedValue == null)
                throw Conflict(MessageConstants.ProjectDossier.MonetaryAcceptanceAllocationRequired);
            if (Accepted(s, p.PhaseId) > f.AllocatedValue) throw Conflict(MessageConstants.ProjectDossier.AcceptedValueExceedsAllocation);
        }
    }

    private void ReopenInvalidatedCompletions(ProjectDossierState s, ProjectAcceptance old, ProjectDocumentActionRequest r)
    {
        var closed = s.Phases.Where(p => p.FinalAcceptanceId == old.Id && p.Status == ProjectPhaseStatus.ACCEPTED).ToList();
        if (closed.Count == 0) return;
        PrepareScopeChange(s, closed.Select(p => p.Id), r);
    }

    public Task<ProjectDossierMutationResponse> ActOnAcceptanceAsync(ProjectDocumentActionRequest r, CancellationToken ct) =>
        ExecuteAsync(r, async (s, actor, token) =>
        {
            var a = Acceptance(s, r.DocumentId);
            switch (r.Operation)
            {
                case ProjectDocumentOperation.SIGN:
                    if (a.ReplacesAcceptanceId.HasValue) await RequirePermissionAsync(Application.Common.Constants.Permissions.Project.DocumentCorrect);
                    if (a.ReplacesAcceptanceId.HasValue) ReopenInvalidatedCompletions(s, Acceptance(s, a.ReplacesAcceptanceId.Value), r);
                    if (r.ReopenProject && s.Project.Status is nameof(ProjectStatus.ACCEPTED) or nameof(ProjectStatus.CANCELLED))
                        ReopenProjectForChange(s, r);
                    if (!a.ReplacesAcceptanceId.HasValue || s.Project.Status == nameof(ProjectStatus.CANCELLED)) RequireOpenProject(s);
                    PrepareAcceptanceSignature(s, a, r, actor);
                    var affected = a.Phases.Select(p => p.PhaseId).Concat(a.ReplacesAcceptanceId.HasValue
                        ? Acceptance(s, a.ReplacesAcceptanceId.Value).Phases.Select(p => p.PhaseId) : []).Distinct().ToArray();
                    await AppendAcceptanceSnapshotsAsync(s, affected, a, actor, r.Reason, token);
                    break;
                case ProjectDocumentOperation.SUBMIT:
                    Draft(a.Status); a.Status = ProjectDocumentStatus.PENDING_SIGNATURE; break;
                case ProjectDocumentOperation.RETURN_TO_DRAFT:
                    if (a.Status != ProjectDocumentStatus.PENDING_SIGNATURE) throw Conflict(MessageConstants.ProjectDossier.AcceptanceNotPendingSignature);
                    a.Status = ProjectDocumentStatus.DRAFT; break;
                case ProjectDocumentOperation.CANCEL:
                    CanSign(a.Status); a.Status = ProjectDocumentStatus.CANCELLED; break;
                case ProjectDocumentOperation.DELETE:
                    Draft(a.Status); dossier.DeleteAcceptance(a); return new(a.Id, 0, "DELETED");
                case ProjectDocumentOperation.VOID:
                    RequireReason(r.Reason);
                    if (a.Status != ProjectDocumentStatus.SIGNED || s.Acceptances.Any(x => x.ReplacesAcceptanceId == a.Id && x.Status == ProjectDocumentStatus.SIGNED))
                        throw Conflict(MessageConstants.ProjectDossier.AcceptanceVoidNotAllowed);
                    ReopenInvalidatedCompletions(s, a, r);
                    a.Status = ProjectDocumentStatus.VOIDED; a.VoidReason = Text(r.Reason); a.VoidedAt = Now; a.VoidedByUserId = actor;
                    // Voiding a replacement restores the preceding signed record. Recompute the union of both sets of phases.
                    var ids = a.Phases.Select(p => p.PhaseId).Concat(a.ReplacesAcceptanceId.HasValue
                        ? Acceptance(s, a.ReplacesAcceptanceId.Value).Phases.Select(p => p.PhaseId) : []).Distinct().ToArray();
                    ValidateTerms(s);
                    ValidateAcceptedAllocations(s);
                    await AppendAcceptanceSnapshotsAsync(s, ids, a, actor, r.Reason, token);
                    break;
                case ProjectDocumentOperation.REPLACEMENT_DRAFT:
                    RequireReason(r.Reason);
                    if (a.Status != ProjectDocumentStatus.SIGNED || s.Acceptances.Any(x => x.ReplacesAcceptanceId == a.Id && x.Status is ProjectDocumentStatus.SIGNED or ProjectDocumentStatus.DRAFT or ProjectDocumentStatus.PENDING_SIGNATURE))
                        throw Conflict(MessageConstants.ProjectDossier.AcceptanceReplacementNotAllowed);
                    var replacement = CloneAcceptance(a); dossier.AddAcceptance(replacement); await dossier.SaveAsync(token);
                    return new(replacement.Id, 0, replacement.Status.ToString());
                default: throw Invalid(MessageConstants.ProjectDossier.AcceptanceOperationInvalid);
            }
            return new(a.Id, 0, a.Status.ToString());
        }, ct);

    private static ProjectAcceptance CloneAcceptance(ProjectAcceptance a) => new()
    {
        ProjectId = a.ProjectId, Name = a.Name, Summary = a.Summary, OwnerUserId = a.OwnerUserId,
        AcceptanceDate = a.AcceptanceDate, ResultSummary = a.ResultSummary, OpenIssues = a.OpenIssues,
        Currency = a.Currency, ReplacesAcceptanceId = a.Id,
        OurSignerName = a.OurSignerName, OurSignerTitle = a.OurSignerTitle,
        CustomerSignerName = a.CustomerSignerName, CustomerSignerTitle = a.CustomerSignerTitle,
        Addenda = a.Addenda.Select(l => new ProjectAcceptanceAddendum { ProjectId = l.ProjectId, AddendumId = l.AddendumId }).ToList(),
        Phases = a.Phases.Select(p => new ProjectAcceptancePhase
        {
            ProjectId = p.ProjectId, PhaseId = p.PhaseId, AcceptedContent = p.AcceptedContent, ValueKind = p.ValueKind,
            AcceptedValue = p.AcceptedValue, CompletesPhaseScope = p.CompletesPhaseScope, RemainingIssues = p.RemainingIssues,
            IssueDueDate = p.IssueDueDate, Sows = p.Sows.Select(l => new ProjectAcceptancePhaseSow
                { ProjectId = l.ProjectId, PhaseId = l.PhaseId, SowVersionId = l.SowVersionId }).ToList()
        }).ToList()
    };

    private void ValidateAcceptedAllocations(ProjectDossierState s)
    {
        foreach (var p in s.Phases)
        {
            var amount = Accepted(s, p.Id);
            var allocation = s.LatestPhaseFinances.GetValueOrDefault(p.Id)?.AllocatedValue;
            if (amount > 0 && (allocation == null || amount > allocation))
                throw Conflict(MessageConstants.ProjectDossier.AcceptedAllocationInvalid);
        }
    }
}
