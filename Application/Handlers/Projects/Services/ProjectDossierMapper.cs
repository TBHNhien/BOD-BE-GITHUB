using Application.Handlers.Projects.DTOs;
using Domain.Entities.Business;
using Domain.Entities.System;
using Domain.Enums;

namespace Application.Handlers.Projects.Services;

public static class ProjectDossierMapper
{
    public static ProjectAddendumResponse Addendum(ProjectContractAddendum e, long revision, bool superseded) => new()
    {
        Id = e.Id, ProjectRevision = revision, CreatedAt = e.CreatedAt, UpdatedAt = e.LastModifiedAt,
        ProjectId = e.ProjectId,
        Number = e.Number,
        Name = e.Name,
        Summary = e.Summary,
        OwnerUserId = e.OwnerUserId,
        Status = e.Status,
        SignedDate = e.SignedDate,
        EffectiveDate = e.EffectiveDate,
        ApplicationOrder = e.ApplicationOrder,
        AffectsScope = e.AffectsScope,
        AffectsValue = e.AffectsValue,
        AffectsTax = e.AffectsTax,
        AffectsSchedule = e.AffectsSchedule,
        AffectsPaymentTerms = e.AffectsPaymentTerms,
        AffectsOther = e.AffectsOther,
        ChangeSummary = e.ChangeSummary,
        ValueDelta = e.ValueDelta,
        TaxDelta = e.TaxDelta,
        NewExpiryDate = e.NewExpiryDate,
        NewPaymentTerms = e.NewPaymentTerms,
        AffectedScope = e.AffectedScope,
        ReplacesAddendumId = e.ReplacesAddendumId,
        OurSignerName = e.OurSignerName,
        OurSignerTitle = e.OurSignerTitle,
        CustomerSignerName = e.CustomerSignerName,
        CustomerSignerTitle = e.CustomerSignerTitle,
        MissingSignedCopyReason = e.MissingSignedCopyReason,
        ConfirmedByUserId = e.ConfirmedByUserId,
        ConfirmedAt = e.ConfirmedAt,
        VoidReason = e.VoidReason,
        VoidedByUserId = e.VoidedByUserId,
        VoidedAt = e.VoidedAt,
        DisplayStatus = superseded ? "SUPERSEDED" : e.Status.ToString(),
        MissingSignedCopy = e.Status == ProjectDocumentStatus.SIGNED && !e.Files.Any(f => f.FileRole == ProjectDocumentFileRole.SIGNED_COPY),
        Phases = e.Phases.Select(p => new ProjectDocumentPhaseRequest(p.PhaseId, p.Notes)).ToList(),
        Files = e.Files.Select(f => File(e.ProjectId, f.File, f.FileRole, f.Caption, f.AttachedByUserId, f.AttachedAt)).ToList()
    };

    public static ProjectSowVersionResponse Version(ProjectSowVersion e, long revision, bool current) => new()
    {
        Id = e.Id, ProjectRevision = revision, CreatedAt = e.CreatedAt, UpdatedAt = e.LastModifiedAt,
        ProjectId = e.ProjectId,
        SowId = e.SowId,
        VersionNumber = e.VersionNumber,
        PreviousVersionId = e.PreviousVersionId,
        BasisAddendumId = e.BasisAddendumId,
        Name = e.Name,
        Summary = e.Summary,
        OwnerUserId = e.OwnerUserId,
        Status = e.Status,
        ScopeText = e.ScopeText,
        OutOfScopeText = e.OutOfScopeText,
        DeliverablesText = e.DeliverablesText,
        AcceptanceCriteriaText = e.AcceptanceCriteriaText,
        CustomerResponsibilitiesText = e.CustomerResponsibilitiesText,
        PlannedStartDate = e.PlannedStartDate,
        PlannedEndDate = e.PlannedEndDate,
        ConfirmationMethod = e.ConfirmationMethod,
        ConfirmationDate = e.ConfirmationDate,
        ConfirmationDescription = e.ConfirmationDescription,
        SignedDate = e.SignedDate,
        OurSignerName = e.OurSignerName,
        OurSignerTitle = e.OurSignerTitle,
        CustomerSignerName = e.CustomerSignerName,
        CustomerSignerTitle = e.CustomerSignerTitle,
        MissingSignedCopyReason = e.MissingSignedCopyReason,
        ConfirmedByUserId = e.ConfirmedByUserId,
        ConfirmedAt = e.ConfirmedAt,
        VoidReason = e.VoidReason,
        VoidedByUserId = e.VoidedByUserId,
        VoidedAt = e.VoidedAt,
        DisplayStatus = e.Status == ProjectSowVersionStatus.CONFIRMED && !current ? "SUPERSEDED" : e.Status.ToString(),
        MissingSignedCopy = e.Status == ProjectSowVersionStatus.CONFIRMED && !e.Files.Any(f => f.FileRole is ProjectDocumentFileRole.SIGNED_COPY or ProjectDocumentFileRole.CONFIRMATION_EVIDENCE),
        Phases = e.Phases.Select(p => new ProjectDocumentPhaseRequest(p.PhaseId, p.Notes)).ToList(),
        Files = e.Files.Select(f => File(e.ProjectId, f.File, f.FileRole, f.Caption, f.AttachedByUserId, f.AttachedAt)).ToList()
    };

    public static ProjectAcceptanceResponse Acceptance(ProjectAcceptance e, long revision, bool current) => new()
    {
        Id = e.Id, ProjectRevision = revision, CreatedAt = e.CreatedAt, UpdatedAt = e.LastModifiedAt,
        ProjectId = e.ProjectId,
        Number = e.Number,
        Name = e.Name,
        Summary = e.Summary,
        OwnerUserId = e.OwnerUserId,
        Status = e.Status,
        AcceptanceDate = e.AcceptanceDate,
        SignedDate = e.SignedDate,
        ResultSummary = e.ResultSummary,
        OpenIssues = e.OpenIssues,
        ReportedCumulativeAmount = e.ReportedCumulativeAmount,
        Currency = e.Currency,
        ReplacesAcceptanceId = e.ReplacesAcceptanceId,
        OurSignerName = e.OurSignerName,
        OurSignerTitle = e.OurSignerTitle,
        CustomerSignerName = e.CustomerSignerName,
        CustomerSignerTitle = e.CustomerSignerTitle,
        MissingSignedCopyReason = e.MissingSignedCopyReason,
        ConfirmedByUserId = e.ConfirmedByUserId,
        ConfirmedAt = e.ConfirmedAt,
        VoidReason = e.VoidReason,
        VoidedByUserId = e.VoidedByUserId,
        VoidedAt = e.VoidedAt,
        DisplayStatus = e.Status == ProjectDocumentStatus.SIGNED && !current ? "SUPERSEDED" : e.Status.ToString(),
        MissingSignedCopy = e.Status == ProjectDocumentStatus.SIGNED && !e.Files.Any(f => f.FileRole == ProjectDocumentFileRole.SIGNED_COPY),
        IsCurrent = current, AcceptedValueThisTime = e.Phases.Sum(p => p.AcceptedValue ?? 0),
        BasisAddendumIds = e.Addenda.Select(x => x.AddendumId).ToList(),
        Phases = e.Phases.Select(p => new ProjectAcceptancePhaseResponse { PhaseId = p.PhaseId, AcceptedContent = p.AcceptedContent, ValueKind = p.ValueKind, AcceptedValue = p.AcceptedValue, CompletesPhaseScope = p.CompletesPhaseScope, RemainingIssues = p.RemainingIssues, IssueDueDate = p.IssueDueDate, SowVersionIds = p.Sows.Select(x => x.SowVersionId).ToList() }).ToList(),
        Files = e.Files.Select(f => File(e.ProjectId, f.File, f.FileRole, f.Caption, f.AttachedByUserId, f.AttachedAt)).ToList()
    };

    public static ProjectDocumentFileResponse File(ulong projectId, FileAttachment file, ProjectDocumentFileRole role, string? caption, ulong actor, DateTime at) =>
        new(file.Id, role, caption, file.FileName, file.Size, file.ContentType, actor, at,
            $"/api/projects/{projectId}/document-files/{file.Id}/download");
}