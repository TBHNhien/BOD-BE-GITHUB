using Application.Common.Constants;
using Application.Common.Models;
using Application.Handlers.Projects.DTOs;
using Application.Interfaces.Repositories.Business;
using Application.Interfaces.Services;
using Domain.Entities.Business;
using Domain.Enums;
using Domain.Exceptions;

namespace Application.Handlers.Projects.Services;

public enum ProjectDossierQueryKind { OVERVIEW, ADDENDA, ADDENDUM, SOWS, SOW, SOW_VERSION, ACCEPTANCES, ACCEPTANCE, PHASE, TERMS, ALLOCATIONS }

public class ProjectDossierReader(IProjectDossierRepository repository, IDateTimeService clock)
{
    public async Task<object> ReadAsync(ProjectDossierQueryKind kind, ulong projectId, ulong? id, ulong? versionId,
        ProjectDossierListFilter filter, DateOnly? asOfDate, CancellationToken ct)
    {
        var s = await repository.LoadAsync(projectId, false, ct) ?? throw new ProjectDossierException(404, MessageConstants.ProjectDossier.ProjectNotFound);
        var today = DateOnly.FromDateTime(clock.SeaNow);
        var eligible = s.Addenda.Where(a => a.Status == ProjectDocumentStatus.SIGNED && a.EffectiveDate <= today).ToList();
        var replaced = eligible.Where(a => a.ReplacesAddendumId.HasValue).Select(a => a.ReplacesAddendumId!.Value).ToHashSet();
        var signed = s.Acceptances.Where(a => a.Status == ProjectDocumentStatus.SIGNED).ToList();
        var replacedAcceptances = signed.Where(a => a.ReplacesAcceptanceId.HasValue).Select(a => a.ReplacesAcceptanceId!.Value).ToHashSet();
        var active = signed.Where(a => !replacedAcceptances.Contains(a.Id)).ToList();
        var addenda = s.Addenda.OrderByDescending(a => a.Id).Select(a => ProjectDossierMapper.Addendum(a, s.Project.Revision, replaced.Contains(a.Id))).ToList();
        var sows = s.Sows.OrderByDescending(a => a.Id).Select(a => new ProjectSowResponse
        {
            Id = a.Id, ProjectId = projectId, Number = a.Number, CurrentVersionId = a.CurrentVersionId, ProjectRevision = s.Project.Revision,
            Versions = a.Versions.OrderByDescending(v => v.VersionNumber).Select(v => ProjectDossierMapper.Version(v, s.Project.Revision, a.CurrentVersionId == v.Id)).ToList()
        }).ToList();
        var acceptances = s.Acceptances.OrderByDescending(a => a.Id).Select(a => ProjectDossierMapper.Acceptance(a, s.Project.Revision, active.Any(x => x.Id == a.Id))).ToList();
        var terms = s.Contract == null ? null : ProjectContractTerms.Resolve(s.Contract, s.Addenda, asOfDate ?? today);
        var allocations = s.Phases.Where(p => p.Status != ProjectPhaseStatus.CANCELLED || s.LatestPhaseFinances.ContainsKey(p.Id))
            .Select(p => new { phaseId = p.Id, code = p.Code, name = p.Name, status = p.Status,
                allocatedValue = s.LatestPhaseFinances.GetValueOrDefault(p.Id)?.AllocatedValue,
                acceptedAmount = active.SelectMany(a => a.Phases).Where(l => l.PhaseId == p.Id).Sum(l => l.AcceptedValue ?? 0) }).ToList();
        var knownAllocation = allocations.Sum(p => p.allocatedValue ?? 0);
        var missingAllocation = allocations.Any(p => p.allocatedValue == null);
        switch (kind)
        {
            case ProjectDossierQueryKind.ADDENDA:
                return Page(addenda.Where(a => Match(filter, a.Number, a.Name, a.DisplayStatus, a.MissingSignedCopy, a.EffectiveDate,
                    a.Phases.Select(p => p.PhaseId))), filter);
            case ProjectDossierQueryKind.ADDENDUM: return addenda.SingleOrDefault(a => a.Id == id) ?? throw NotFound();
            case ProjectDossierQueryKind.SOWS:
                return Page(sows.Where(a => a.Versions.Any(v => Match(filter, a.Number, v.Name, v.DisplayStatus, v.MissingSignedCopy,
                    v.ConfirmationDate, v.Phases.Select(p => p.PhaseId)))), filter);
            case ProjectDossierQueryKind.SOW: return sows.SingleOrDefault(a => a.Id == id) ?? throw NotFound();
            case ProjectDossierQueryKind.SOW_VERSION:
                return sows.SingleOrDefault(a => a.Id == id)?.Versions.SingleOrDefault(v => v.Id == versionId) ?? throw NotFound();
            case ProjectDossierQueryKind.ACCEPTANCES:
                return Page(acceptances.Where(a => Match(filter, a.Number, a.Name, a.DisplayStatus, a.MissingSignedCopy, a.AcceptanceDate,
                    a.Phases.Select(p => p.PhaseId))), filter);
            case ProjectDossierQueryKind.ACCEPTANCE: return acceptances.SingleOrDefault(a => a.Id == id) ?? throw NotFound();
            case ProjectDossierQueryKind.TERMS:
                return new { projectId, projectRevision = s.Project.Revision, terms,
                    baselineContractValue = s.Contract?.ContractValue, baselineTaxAmount = s.Contract?.TaxAmount };
            case ProjectDossierQueryKind.ALLOCATIONS:
                return new { projectId, projectRevision = s.Project.Revision, contractValue = terms?.ContractValue,
                    items = allocations, knownAllocatedValue = knownAllocation, isComplete = !missingAllocation && allocations.Count > 0,
                    unallocatedValue = terms?.ContractValue - knownAllocation };
            case ProjectDossierQueryKind.PHASE:
                var p = s.Phases.SingleOrDefault(p => p.Id == id) ?? throw NotFound();
                return new { projectId, projectRevision = s.Project.Revision,
                    phase = ProjectPhaseResponse.From(p, s.LatestPhaseFinances.TryGetValue(p.Id, out var pf) ? ProjectPhaseFinanceResponse.From(pf, pf.Currency) : null),
                    addenda = addenda.Where(a => a.AffectedScope == ProjectDocumentScope.WHOLE_PROJECT || a.Phases.Any(l => l.PhaseId == p.Id)),
                    sows = sows.Where(a => a.Versions.Any(v => v.Phases.Any(l => l.PhaseId == p.Id))),
                    acceptances = acceptances.Where(a => a.Phases.Any(l => l.PhaseId == p.Id)) };
            default:
                var warnings = new List<string>();
                if (terms == null) warnings.Add(MessageConstants.ProjectDossier.ContractMissingWarning);
                if (missingAllocation || terms != null && knownAllocation != terms.ContractValue) warnings.Add(MessageConstants.ProjectDossier.AllocationIncompleteWarning);
                if (addenda.Any(a => a.MissingSignedCopy) || acceptances.Any(a => a.MissingSignedCopy) || sows.SelectMany(a => a.Versions).Any(a => a.MissingSignedCopy)) warnings.Add(MessageConstants.ProjectDossier.DocumentEvidenceMissingWarning);
                if (s.Contract != null && s.Contract.Status != ProjectContractStatus.DRAFT && !s.Contract.Files.Any(f => f.FileRole == ProjectDocumentFileRole.SIGNED_COPY)) warnings.Add(MessageConstants.ProjectDossier.ContractSignedCopyMissingWarning);
                if (s.Phases.Any(p => p.Status is not (ProjectPhaseStatus.ACCEPTED or ProjectPhaseStatus.CANCELLED) && p.PlannedEndDate < today)) warnings.Add(MessageConstants.ProjectDossier.PhaseOverdueWarning);
                if (s.Phases.Any(p => p.NextActionDueDate < today && p.Status is not (ProjectPhaseStatus.ACCEPTED or ProjectPhaseStatus.CANCELLED))) warnings.Add(MessageConstants.ProjectDossier.NextActionOverdueWarning);
                if (s.LatestPhaseFinances.Values.Any(f => f.ExpectedPaymentDate < today)) warnings.Add(MessageConstants.ProjectDossier.ExpectedPaymentOverdueWarning);
                if (s.Phases.Any(p => !s.LatestPhaseFinances.TryGetValue(p.Id, out var f) || f.LastManualUpdatedAt == null || f.LastManualUpdatedAt < clock.UtcNow.AddDays(-14))) warnings.Add(MessageConstants.ProjectDossier.FinanceStaleWarning);
                if (s.LatestPhaseFinances.Values.Any(f => f.ActualCostCumulative > f.BudgetCost)) warnings.Add(MessageConstants.ProjectDossier.BudgetExceededWarning);
                return new { projectId, projectRevision = s.Project.Revision, s.Project.Code, s.Project.Name, s.Project.Status,
                    s.Project.ProgressPercent, terms, latestFinance = s.LatestFinance == null ? null : ProjectFinanceResponse.From(s.LatestFinance),
                    currentForecastPnL = terms?.ContractValue - s.LatestFinance?.ActualCostCumulative - s.LatestFinance?.EstimatedRemainingCost,
                    knownAllocatedValue = knownAllocation, allocationComplete = !missingAllocation && allocations.Count > 0,
                    acceptedAmount = active.SelectMany(a => a.Phases).Sum(p => p.AcceptedValue ?? 0),
                    addendumCount = addenda.Count, sowCount = sows.Count, acceptanceCount = acceptances.Count,
                    pendingSignatureCount = addenda.Count(a => a.Status == ProjectDocumentStatus.PENDING_SIGNATURE) + acceptances.Count(a => a.Status == ProjectDocumentStatus.PENDING_SIGNATURE),
                    warnings };
        }
    }

    private static bool Match(ProjectDossierListFilter f, string? number, string name, string status, bool missing, DateOnly? date, IEnumerable<ulong> phases) =>
        (string.IsNullOrWhiteSpace(f.Q) || $"{number} {name}".Contains(f.Q.Trim(), StringComparison.OrdinalIgnoreCase)) &&
        (string.IsNullOrWhiteSpace(f.Status) || status == f.Status) && (f.MissingSignedCopy == null || missing == f.MissingSignedCopy) &&
        (f.FromDate == null || date >= f.FromDate) && (f.ToDate == null || date <= f.ToDate) &&
        (f.PhaseId == null || phases.Contains(f.PhaseId.Value));
    private static PaginationResponse<T> Page<T>(IEnumerable<T> query, ProjectDossierListFilter f) where T : class
    {
        var all = query.ToList();
        return new() { Page = f.Page, Size = f.PageSize, Total = all.Count, TotalPages = (int)Math.Ceiling(all.Count / (double)f.PageSize), Items = all.Skip((f.Page - 1) * f.PageSize).Take(f.PageSize).ToList() };
    }
    private static ProjectDossierException NotFound() => new(404, MessageConstants.ProjectDossier.DocumentNotFound);
}

