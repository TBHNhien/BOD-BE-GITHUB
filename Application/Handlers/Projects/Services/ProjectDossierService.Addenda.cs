using Application.Common.Constants;
using Application.Handlers.Projects.DTOs;
using Domain.Entities.Business;
using Domain.Enums;

namespace Application.Handlers.Projects.Services;

public partial class ProjectDossierService
{
    public Task<ProjectDossierMutationResponse> SaveAddendumAsync(ProjectAddendumWriteRequest r, CancellationToken ct) =>
        ExecuteAsync(r, async (s, actor, token) =>
        {
            Contract(s);
            var item = r.AddendumId.HasValue ? Addendum(s, r.AddendumId.Value) : new ProjectContractAddendum
                { ProjectId = s.Project.Id, ApplicationOrder = await dossier.NextAddendumOrderAsync(s.Project.Id, token) };
            Draft(item.Status);
            Patch(r, item);
            await CheckOwnerAsync(item.OwnerUserId, token);
            await CheckNumberAsync(ProjectDocumentKind.ADDENDUM, s, item.Number, r.AddendumId, token);
            if (r.Specifies(nameof(r.Phases)))
            {
                foreach (var old in item.Phases.Where(p => !r.Phases.Any(n => n.PhaseId == p.PhaseId)).ToList())
                { dossier.RemoveAddendumPhase(old); item.Phases.Remove(old); }
                foreach (var p in r.Phases)
                {
                    Phase(s, p.PhaseId);
                    var link = item.Phases.SingleOrDefault(n => n.PhaseId == p.PhaseId);
                    if (link == null) item.Phases.Add(new() { ProjectId = s.Project.Id, PhaseId = p.PhaseId, Notes = Text(p.Notes) });
                    else link.Notes = Text(p.Notes);
                }
            }
            if (!r.AddendumId.HasValue) dossier.AddAddendum(item);
            await dossier.SaveAsync(token);
            return new(item.Id, 0, item.Status.ToString());
        }, ct);

    private void PrepareAddendumSignature(ProjectDossierState s, ProjectContractAddendum a, ProjectDocumentActionRequest r, ulong actor)
    {
        CanSign(a.Status);
        if (Contract(s).Status is not (ProjectContractStatus.SIGNED or ProjectContractStatus.EFFECTIVE))
            throw Conflict(MessageConstants.ProjectDossier.AddendumSignedContractRequired);
        CheckNumberRequired(a.Number);
        SignedDate(r.SignedDate);
        Evidence(a.Files.Any(f => f.FileRole == ProjectDocumentFileRole.SIGNED_COPY), r.MissingSignedCopyReason);
        if (a.EffectiveDate == null) throw Invalid(MessageConstants.ProjectDossier.AddendumEffectiveDateRequired);
        if (!a.AffectsScope && !a.AffectsValue && !a.AffectsTax && !a.AffectsSchedule && !a.AffectsPaymentTerms && !a.AffectsOther)
            throw Invalid(MessageConstants.ProjectDossier.AddendumChangeTypeRequired);
        if (Text(a.ChangeSummary) == null) throw Invalid(MessageConstants.ProjectDossier.AddendumChangeSummaryRequired);
        if (!a.AffectsValue && a.ValueDelta != 0) throw Invalid(MessageConstants.ProjectDossier.AddendumValueDeltaMustBeZero);
        if (!a.AffectsTax && a.TaxDelta.HasValue) throw Invalid(MessageConstants.ProjectDossier.AddendumTaxDeltaNotAllowed);
        if (a.AffectsSchedule && a.NewExpiryDate == null) throw Invalid(MessageConstants.ProjectDossier.AddendumExpiryDateRequired);
        if (a.AffectsPaymentTerms && Text(a.NewPaymentTerms) == null) throw Invalid(MessageConstants.ProjectDossier.AddendumPaymentTermsRequired);
        if (a.AffectedScope == ProjectDocumentScope.SELECTED_PHASES && a.Phases.Count == 0)
            throw Invalid(MessageConstants.ProjectDossier.AddendumPhasesRequired);
        if (a.AffectedScope == ProjectDocumentScope.WHOLE_PROJECT && a.Phases.Count != 0)
            throw Invalid(MessageConstants.ProjectDossier.WholeProjectPhasesNotAllowed);
        if (a.ReplacesAddendumId is { } previousId)
        {
            var previous = Addendum(s, previousId);
            if (previous.Status != ProjectDocumentStatus.SIGNED || s.Addenda.Any(x => x.Id != a.Id && x.ReplacesAddendumId == previousId && x.Status == ProjectDocumentStatus.SIGNED))
                throw Conflict(MessageConstants.ProjectDossier.OriginalAddendumUnavailable);
            if (a.EffectiveDate != previous.EffectiveDate) throw Invalid(MessageConstants.ProjectDossier.ReplacementEffectiveDateMustMatch);
            a.ApplicationOrder = previous.ApplicationOrder;
            RequireReason(r.Reason);
        }
        a.SignedDate = r.SignedDate;
        a.MissingSignedCopyReason = Text(r.MissingSignedCopyReason);
        a.ConfirmedAt = Now;
        a.ConfirmedByUserId = actor;
        a.Status = ProjectDocumentStatus.SIGNED;
        ValidateTerms(s);
    }

    public Task<ProjectDossierMutationResponse> ActOnAddendumAsync(ProjectDocumentActionRequest r, CancellationToken ct) =>
        ExecuteAsync(r, async (s, actor, token) =>
        {
            var a = Addendum(s, r.DocumentId);
            switch (r.Operation)
            {
                case ProjectDocumentOperation.SIGN:
                    if (a.ReplacesAddendumId.HasValue) await RequirePermissionAsync(Application.Common.Constants.Permissions.Project.DocumentCorrect);
                    if (a.AffectsScope)
                        PrepareScopeChange(s, a.AffectedScope == ProjectDocumentScope.WHOLE_PROJECT
                            ? s.Phases.Select(p => p.Id) : a.Phases.Select(p => p.PhaseId), r);
                    else { ReopenProjectForChange(s, r); RequireOpenProject(s); }
                    PrepareAddendumSignature(s, a, r, actor);
                    if (r.Allocations != null) await ApplyAllocationsAsync(s, r.Allocations, actor, r.Reason, token, a.Id);
                    await RefreshFinanceAsync(s, ProjectFinanceUpdateOrigin.CONTRACT, actor, token, sourceAddendum: a.Id, reason: r.Reason);
                    break;
                case ProjectDocumentOperation.SUBMIT:
                    Draft(a.Status); a.Status = ProjectDocumentStatus.PENDING_SIGNATURE; break;
                case ProjectDocumentOperation.RETURN_TO_DRAFT:
                    if (a.Status != ProjectDocumentStatus.PENDING_SIGNATURE) throw Conflict(MessageConstants.ProjectDossier.DocumentNotPendingSignature);
                    a.Status = ProjectDocumentStatus.DRAFT; break;
                case ProjectDocumentOperation.CANCEL:
                    CanSign(a.Status); a.Status = ProjectDocumentStatus.CANCELLED; break;
                case ProjectDocumentOperation.DELETE:
                    Draft(a.Status); dossier.DeleteAddendum(a); return new(a.Id, 0, "DELETED");
                case ProjectDocumentOperation.VOID:
                    RequireReason(r.Reason);
                    ReopenProjectForChange(s, r); RequireOpenProject(s);
                    if (a.Status != ProjectDocumentStatus.SIGNED || s.Addenda.Any(x => x.ReplacesAddendumId == a.Id && x.Status == ProjectDocumentStatus.SIGNED))
                        throw Conflict(MessageConstants.ProjectDossier.AddendumVoidNotAllowed);
                    if (s.Sows.SelectMany(x => x.Versions).Any(v => v.Status == ProjectSowVersionStatus.CONFIRMED && v.BasisAddendumId == a.Id) ||
                        ActiveAcceptances(s).Any(x => x.Addenda.Any(l => l.AddendumId == a.Id)))
                        throw Conflict(MessageConstants.ProjectDossier.AddendumHasDependents);
                    a.Status = ProjectDocumentStatus.VOIDED; a.VoidReason = Text(r.Reason); a.VoidedAt = Now; a.VoidedByUserId = actor;
                    ValidateTerms(s);
                    if (r.Allocations != null) await ApplyAllocationsAsync(s, r.Allocations, actor, r.Reason, token, a.Id);
                    await RefreshFinanceAsync(s, ProjectFinanceUpdateOrigin.CORRECTION, actor, token, sourceAddendum: a.Id, reason: r.Reason);
                    break;
                case ProjectDocumentOperation.REPLACEMENT_DRAFT:
                    RequireReason(r.Reason);
                    if (a.Status != ProjectDocumentStatus.SIGNED || s.Addenda.Any(x => x.ReplacesAddendumId == a.Id && x.Status is ProjectDocumentStatus.SIGNED or ProjectDocumentStatus.DRAFT or ProjectDocumentStatus.PENDING_SIGNATURE))
                        throw Conflict(MessageConstants.ProjectDossier.AddendumReplacementNotAllowed);
                    var replacement = CloneAddendum(a);
                    dossier.AddAddendum(replacement); await dossier.SaveAsync(token);
                    return new(replacement.Id, 0, replacement.Status.ToString());
                default: throw Invalid(MessageConstants.ProjectDossier.AddendumOperationInvalid);
            }
            return new(a.Id, 0, a.Status.ToString());
        }, ct);

    private static ProjectContractAddendum CloneAddendum(ProjectContractAddendum a) => new()
    {
        ProjectId = a.ProjectId, Name = a.Name, Summary = a.Summary, OwnerUserId = a.OwnerUserId,
        ApplicationOrder = a.ApplicationOrder, ReplacesAddendumId = a.Id, EffectiveDate = a.EffectiveDate,
        AffectsScope = a.AffectsScope, AffectsValue = a.AffectsValue, AffectsTax = a.AffectsTax,
        AffectsSchedule = a.AffectsSchedule, AffectsPaymentTerms = a.AffectsPaymentTerms, AffectsOther = a.AffectsOther,
        ChangeSummary = a.ChangeSummary, ValueDelta = a.ValueDelta, TaxDelta = a.TaxDelta,
        NewExpiryDate = a.NewExpiryDate, NewPaymentTerms = a.NewPaymentTerms, AffectedScope = a.AffectedScope,
        OurSignerName = a.OurSignerName, OurSignerTitle = a.OurSignerTitle, CustomerSignerName = a.CustomerSignerName,
        CustomerSignerTitle = a.CustomerSignerTitle,
        Phases = a.Phases.Select(p => new ProjectContractAddendumPhase { ProjectId = p.ProjectId, PhaseId = p.PhaseId, Notes = p.Notes }).ToList()
    };

    private static void ReopenProjectForChange(ProjectDossierState s, ProjectDocumentActionRequest r)
    {
        if (!r.ReopenProject) return;
        RequireReason(r.Reason);
        if (s.Project.Status is not (nameof(ProjectStatus.ACCEPTED) or nameof(ProjectStatus.CANCELLED)))
            throw Conflict(MessageConstants.ProjectDossier.ProjectNotClosed);
        s.Project.Status = nameof(ProjectStatus.ON_HOLD);
        s.Project.ActualEndDate = null;
    }
}
