using Application.Common.Constants;
using Application.Common.Helpers;
using Application.Handlers.Projects.DTOs;
using Application.Interfaces.Persistence;
using Application.Interfaces.Repositories.Business;
using Application.Interfaces.Repositories.System;
using Application.Interfaces.Services;
using Domain.Entities.Business;
using Domain.Enums;
using Domain.Exceptions;
using FluentValidation;

namespace Application.Handlers.Projects.Services;

public partial class ProjectDossierService(IProjectDossierRepository dossier, IProjectRepository projects,
    IUnitOfWork unitOfWork, ICurrentUserService currentUser, IDateTimeService clock,
    ICurrentOperationService operation, ProjectFinanceRollup rollup, IPolicyRepository policies)
{
    public DateOnly Today => DateOnly.FromDateTime(clock.SeaNow);
    private DateTime Now => ProjectFinanceRollup.ToDatabaseTime(clock.UtcNow);
    private static ProjectDossierException Invalid(string message) => new(400, message);
    public async Task RequirePermissionAsync(string code)
    {
        if (!currentUser.IsSuperAdministrator && (currentUser.UserId is not { } id ||
            !(await policies.GetAllPoliciesByUserId(id)).Contains(code)))
            throw new ProjectDossierException(403, MessageConstants.ProjectDossier.CorrectionPermissionRequired);
    }
    private async Task<ulong> ActorAsync(CancellationToken ct) => currentUser.UserId is { } id &&
        await dossier.UserExistsAsync(id, ct) ? id : throw new ProjectDossierException(401, MessageConstants.User.NotFound);
    public void CheckReportDate(DateOnly? date)
    {
        if (date == null || date > Today) throw Invalid(MessageConstants.ProjectDossier.ReportDateRequired);
    }
    public Task<ProjectDossierMutationResponse> ExecuteAsync(ProjectDossierMutation request,
        Func<Project, CancellationToken, Task<(ulong Id, string Status, object? Details)>> action, CancellationToken ct) =>
        ExecuteCoreAsync(request.ProjectId, request.Reason, request.ExpectedProjectRevision, action, ct);

    private Task<ProjectDossierMutationResponse> ExecuteCoreAsync(ulong projectId, string? reason, long? expectedRevision,
        Func<Project, CancellationToken, Task<(ulong Id, string Status, object? Details)>> action, CancellationToken ct) =>
        unitOfWork.ExecuteInTransactionAsync<ProjectDossierMutationResponse>(async token =>
        {
            await ActorAsync(token);
            var root = await projects.GetForUpdateAsync(projectId, false, false, token)
                ?? throw new ProjectDossierException(404, MessageConstants.Project.NotFound);
            if (expectedRevision.HasValue) ProjectRevisionGuard.Check(root, expectedRevision.Value);
            var project = (await dossier.LoadAsync(root.Id, true, token))!;
            operation.ChangeSetId ??= Guid.NewGuid();
            var result = await action(project, token);
            project.Revision++;
            if (!string.IsNullOrWhiteSpace(reason)) project.LastChangeReason = reason.Trim();
            await dossier.SaveAsync(token);
            return new(result.Id, project.Revision, result.Status, result.Details);
        }, cancellationToken: ct);

    public async Task ApplyProjectGroupsAsync(Project project, ProjectWriteRequest r, CancellationToken ct)
    {
        var actor = await ActorAsync(ct);
        operation.ChangeSetId ??= Guid.NewGuid();
        if (r.Products != null)
        {
            var legacyProducts = await projects.GetProjectProductsAsync(project.Id, ct);
            var currentLinks = legacyProducts.Where(x => x.RelationType == "IMPLEMENTATION")
                .Select(x => (x.ProductId, x.RelationType)).ToHashSet();
            if (!currentLinks.SetEquals(r.Products.Select(x => (x.ProductId, x.RelationType))))
                throw Invalid(MessageConstants.Project.LegacyProductLinksReadOnly);
        }
        if (r.SalesUserIds != null && !await dossier.SyncSalesAsync(project, r.SalesUserIds, ct))
            throw Invalid(MessageConstants.User.NotFound);
        if (r.Contract != null) await ApplyContractAsync(project, r.Contract, ct);
        if (r.ProgressReport != null) await ApplyProgressAsync(project, r.ProgressReport, ct);
        if (r.Resources != null) await SyncPersonnelCostFromResourcesAsync(project, actor, ct);
    }

    private async Task SyncPersonnelCostFromResourcesAsync(Project project, ulong actor, CancellationToken ct)
    {
        var calculatedPersonnelCost = ProjectDossierReader.CalculateResourcePersonnelCost(project);
        if (!calculatedPersonnelCost.HasValue)
            return;

        var latestCost = ProjectFinancials.LatestCost(project, Today);
        if (latestCost != null && latestCost.Personnel == calculatedPersonnelCost.Value)
            return;

        project.CostBreakdowns.Add(new ProjectCostBreakdown
        {
            ProjectId = project.Id,
            ReportDate = null,
            RecordedAt = Now,
            Personnel = calculatedPersonnelCost.Value,
            InfraCloud = latestCost?.InfraCloud ?? 0m,
            EquipmentIot = latestCost?.EquipmentIot ?? 0m,
            Outsource = latestCost?.Outsource ?? 0m,
            Operations = latestCost?.Operations ?? 0m,
            Other = latestCost?.Other ?? 0m,
            Currency = project.Currency,
            CreatedByUserId = actor,
            ProjectRevision = project.Revision + 1,
            ChangeSetId = operation.ChangeSetId,
            Notes = latestCost?.Notes
        });

        await rollup.RefreshAsync(project, ct);
    }
    public async Task ApplyContractAsync(Project p, ProjectContractRequest r, CancellationToken ct)
    {
        await new ProjectContractRequestValidator().ValidateAndThrowAsync(r, ct);
        if (r.Currency != null && r.Currency != p.Currency) throw Invalid(MessageConstants.Project.ContractCurrencyLocked);
        if (r.OwnerUserId.HasValue && !await dossier.UserExistsAsync(r.OwnerUserId.Value, ct)) throw Invalid(MessageConstants.User.NotFound);
        var actor = await ActorAsync(ct);
        p.Contract ??= new ProjectContract { Id = p.Id, Project = p, Currency = p.Currency, Status = ProjectContractStatus.DRAFT };
        var c = p.Contract;
        if (r.ContractValueSpecified || r.TaxAmountSpecified)
        {
            // Contract values are edited directly; keep observations without a correction workflow.
            var reportDate = r.ValueAsOfDate ?? Today;
            CheckReportDate(reportDate);
            c.ValueReports.Add(new()
            {
                ProjectId = p.Id,
                ReportDate = reportDate,
                RecordedAt = Now,
                ContractValue = r.ContractValue,
                TaxAmount = r.TaxAmount,
                ChangedFields = new[] { r.ContractValueSpecified ? nameof(r.ContractValue) : null,
                    r.TaxAmountSpecified ? nameof(r.TaxAmount) : null }.OfType<string>().ToArray(),
                Currency = p.Currency,
                CreatedByUserId = actor,
                ProjectRevision = p.Revision + 1,
                ChangeSetId = operation.ChangeSetId,
                Reason = r.Reason
            });
            await dossier.SaveAsync(ct);
            var current = ProjectContractTerms.Resolve(c, Today);
            c.ContractValue = current.ContractValue; c.TaxAmount = current.TaxAmount;
        }
        r.ApplyTo(c);
    }
    public Task<ProjectDossierMutationResponse> UpdateFinanceAsync(ProjectFinanceUpdateRequest r, CancellationToken ct) =>
        ExecuteAsync(r, async (p, token) =>
        {
            var phase = p.Phases.SingleOrDefault(x => x.Id == r.PhaseId)
                ?? throw new ProjectDossierException(404, MessageConstants.Project.PhaseNotFound);
            var f = await ApplyFinanceAsync(p, phase, r, token);
            return (f.Id, "RECORDED", new { phaseId = phase.Id });
        }, ct);
    public async Task<ProjectPhaseFinance> ApplyFinanceAsync(Project p, ProjectPhase phase, ProjectFinanceUpdateRequest r, CancellationToken ct)
    {
        await RequirePermissionAsync(Permissions.Project.FinanceUpdate);
        r.ProjectId = p.Id; r.PhaseId = phase.Id;
        await new ProjectFinanceUpdateValidator().ValidateAndThrowAsync(r, ct);
        // Explicit confirmation of a net receipt starts the new model; never copy legacy recognized revenue/gross cash.
        phase.UsesReceiptFinance = true;
        return await AppendReceiptAsync(p, phase, r.ReceivedAmount, r.Notes, ct);
    }
    private async Task<ProjectPhaseFinance> AppendReceiptAsync(Project p, ProjectPhase phase, decimal? received, string? notes, CancellationToken ct)
    {
        var actor = await ActorAsync(ct);
        var f = new ProjectPhaseFinance
        {
            ProjectId = p.Id, PhaseId = phase.Id, Currency = p.Currency,
            ReportDate = Today, ReceiptDate = phase.AcceptedDate, RecordedAt = Now,
            CreatedByUserId = actor, LastManualUpdatedAt = Now, LastManualUpdatedByUserId = actor,
            ProjectRevision = p.Revision + 1, ChangeSetId = operation.ChangeSetId,
            UpdateOrigin = ProjectFinanceUpdateOrigin.PHASE_RECEIPT, Notes = notes,
            ReceivedAmountCumulative = received, RecognizedRevenueCumulative = received,
            ChangedFields = ProjectFinancials.Metrics.Keys.ToArray()
        };
        phase.Finances.Add(f);
        await rollup.RefreshAsync(p, ct);
        await dossier.SaveAsync(ct);
        return f;
    }
    public Task<ProjectDossierMutationResponse> SaveFinancialDetailsAsync(ProjectFinancialDetailsRequest r, CancellationToken ct) =>
        ExecuteAsync(r, async (p, token) =>
        {
            await RequirePermissionAsync(Permissions.Project.FinanceUpdate); var actor = await ActorAsync(token);
            if (r.CostBreakdown == null) throw Invalid(MessageConstants.ProjectDossier.FinancialGroupRequired);
            if (r.CostBreakdown is { } cost)
            {
                if (cost.ReportDate.HasValue) CheckReportDate(cost.ReportDate);
                var items = cost.Items.ToDictionary(x => x.Category, x => x.Amount);
                var personnel = items.GetValueOrDefault("PERSONNEL")
                    ?? ProjectDossierReader.CalculateResourcePersonnelCost(p);
                p.CostBreakdowns.Add(new()
                {
                    ProjectId = p.Id,
                    ReportDate = cost.ReportDate,
                    RecordedAt = Now,
                    Personnel = personnel,
                    InfraCloud = items.GetValueOrDefault("INFRA_CLOUD"),
                    EquipmentIot = items.GetValueOrDefault("EQUIPMENT_IOT"),
                    Outsource = items.GetValueOrDefault("OUTSOURCE"),
                    Operations = items.GetValueOrDefault("OPERATIONS"),
                    Other = items.GetValueOrDefault("OTHER"),
                    Currency = p.Currency,
                    CreatedByUserId = actor,
                    ProjectRevision = p.Revision + 1,
                    ChangeSetId = operation.ChangeSetId,
                    Notes = cost.Notes
                });
            }
            await rollup.RefreshAsync(p, token);
            return (p.Id, "RECORDED", null);
        }, ct);
    public Task<ProjectDossierMutationResponse> SaveDocumentAsync(ProjectDocumentRequest r, ulong? documentId, CancellationToken ct) =>
        ExecuteCoreAsync(r.ProjectId, r.Reason, null, async (p, token) =>
        {
            var document = documentId.HasValue ? p.Documents.SingleOrDefault(d => d.Id == documentId)
                ?? throw new ProjectDossierException(404, MessageConstants.ProjectDossier.DocumentNotFound) : null;
            var fileId = r.FileAttachmentId ?? document?.FileAttachmentId;
            if (!fileId.HasValue) throw Invalid(MessageConstants.ProjectDossier.DocumentFileRequired);
            var file = await dossier.GetFileAsync(p.Id, fileId.Value, token)
                ?? throw new ProjectDossierException(404, MessageConstants.ProjectDossier.ProjectFileNotFound);
            var type = r.Type ?? document?.Type ?? throw Invalid(MessageConstants.ProjectDossier.DocumentTypeRequired);
            var phaseId = r.Specifies(nameof(r.PhaseId)) ? r.PhaseId : document?.PhaseId;
            if (phaseId.HasValue && (type != ProjectDocumentType.ACCEPTANCE || !p.Phases.Any(x => x.Id == phaseId && !x.IsGeneralFinance)))
                throw Invalid(MessageConstants.ProjectDossier.DocumentPhaseInvalid);
            if (p.Documents.Any(d => d.FileAttachmentId == file.Id && d.Id != documentId))
                throw new ProjectDossierException(409, MessageConstants.ProjectDossier.FileAlreadyAttached);
            document ??= new ProjectDocument { ProjectId = p.Id, FileAttachmentId = file.Id, DisplayName = file.FileName };
            if (document.Id == 0) p.Documents.Add(document);
            document.FileAttachmentId = file.Id; document.File = file;
            document.Type = type; document.PhaseId = phaseId;
            if (r.Specifies(nameof(r.DisplayName))) document.DisplayName = string.IsNullOrWhiteSpace(r.DisplayName) ? file.FileName : r.DisplayName.Trim();
            if (r.Specifies(nameof(r.DocumentStatus))) document.DocumentStatus = r.DocumentStatus;
            if (r.Specifies(nameof(r.DocumentDate))) document.DocumentDate = r.DocumentDate;
            if (r.Specifies(nameof(r.Notes))) document.Notes = r.Notes;
            if (r.Specifies(nameof(r.AllowAiRead)) && r.AllowAiRead.HasValue) document.AllowAiRead = r.AllowAiRead.Value;
            await dossier.SaveAsync(token);
            return (document.Id, "SAVED", null);
        }, ct);
    public Task<ProjectDossierMutationResponse> DeleteDocumentAsync(ProjectDossierMutation r, ulong documentId, CancellationToken ct) =>
        ExecuteAsync(r, async (p, token) =>
        {
            var document = p.Documents.SingleOrDefault(d => d.Id == documentId) ?? throw new ProjectDossierException(404, MessageConstants.ProjectDossier.DocumentNotFound);
            dossier.RemoveDocument(document); await Task.CompletedTask;
            return (document.Id, "REMOVED", null);
        }, ct);
}
