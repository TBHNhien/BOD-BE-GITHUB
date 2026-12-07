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
        unitOfWork.ExecuteInTransactionAsync<ProjectDossierMutationResponse>(async token =>
        {
            await ActorAsync(token);
            var root = await projects.GetForUpdateAsync(request.ProjectId, false, false, token)
                ?? throw new ProjectDossierException(404, MessageConstants.Project.NotFound);
            ProjectRevisionGuard.Check(root, request.ExpectedProjectRevision);
            var project = (await dossier.LoadAsync(root.Id, true, token))!;
            operation.ChangeSetId ??= Guid.NewGuid();
            var result = await action(project, token);
            project.Revision++;
            if (!string.IsNullOrWhiteSpace(request.Reason)) project.LastChangeReason = request.Reason.Trim();
            await dossier.SaveAsync(token);
            return new(result.Id, project.Revision, result.Status, result.Details);
        }, cancellationToken: ct);

    public async Task ApplyProjectGroupsAsync(Project project, ProjectWriteRequest r, CancellationToken ct)
    {
        await ActorAsync(ct);
        operation.ChangeSetId ??= Guid.NewGuid();
        if (r.Products != null && !await projects.SyncImplementationProductsAsync(project.Id, r.Products, ct))
            throw Invalid(MessageConstants.Product.NotFound);
        if (r.SalesUserIds != null && !await dossier.SyncSalesAsync(project, r.SalesUserIds, ct))
            throw Invalid(MessageConstants.User.NotFound);
        if (r.Contract != null) await ApplyContractAsync(project, r.Contract, ct);
        if (r.ProgressReport != null) await ApplyProgressAsync(project, r.ProgressReport, ct);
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
            CheckReportDate(r.ValueAsOfDate);
            var previous = ProjectContractTerms.Resolve(c, r.ValueAsOfDate!.Value);
            if (c.ValueReports.Count > 0 && (r.ValueAsOfDate < Today || r.ContractValueSpecified && r.ContractValue < previous.ContractValue))
            {
                await RequirePermissionAsync(Permissions.Project.DocumentCorrect);
                if (string.IsNullOrWhiteSpace(r.Reason)) throw Invalid(MessageConstants.ProjectDossier.CorrectionReasonRequired);
            }
            c.ValueReports.Add(new()
            {
                ProjectId = p.Id,
                ReportDate = r.ValueAsOfDate.Value,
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
    public async Task<ProjectPhaseFinance> ApplyFinanceAsync(Project p, ProjectPhase phase, ProjectFinanceUpdateRequest r, CancellationToken ct, bool monthlyCashWrite = false)
    {
        await RequirePermissionAsync(Permissions.Project.FinanceUpdate);
        r.ProjectId = p.Id; r.PhaseId = phase.Id;
        await new ProjectFinanceUpdateValidator().ValidateAndThrowAsync(r, ct);
        if (!monthlyCashWrite && ProjectPhaseMonthlyCash.HasSource(phase) &&
            (r.Specifies(nameof(r.ReceivedAmount)) || r.Specifies(nameof(r.PaidAmount))))
            throw Invalid(MessageConstants.ProjectDossier.CashMonthTotalsReadOnly);
        var actor = await ActorAsync(ct);
        var previous = ProjectFinancials.Phase(phase, Today);
        var f = new ProjectPhaseFinance
        {
            ProjectId = p.Id,
            PhaseId = phase.Id,
            Currency = p.Currency,
            ReportDate = Today,
            RecordedAt = Now,
            CreatedByUserId = actor,
            LastManualUpdatedAt = Now,
            LastManualUpdatedByUserId = actor,
            ProjectRevision = p.Revision + 1,
            ChangeSetId = operation.ChangeSetId,
            UpdateOrigin = ProjectFinanceUpdateOrigin.MANUAL,
            Notes = r.Notes,
            ChangedFields = ProjectFinancials.Metrics.Keys.ToArray()
        };
        // Store an automatic snapshot using the existing schema. These are replacements, never deltas.
        foreach (var (name, get) in ProjectFinancials.Metrics) ProjectFinancials.Set(f, name, previous == null ? null : get(previous));
        foreach (var name in r.ChangedFields)
            ProjectFinancials.Set(f, ProjectFinanceUpdateRequest.StorageFields[name], (decimal?)typeof(ProjectFinanceUpdateRequest).GetProperty(name)!.GetValue(r));
        phase.Finances.Add(f);
        await rollup.RefreshAsync(p, ct);
        await dossier.SaveAsync(ct);
        return f;
    }
    public Task<ProjectDossierMutationResponse> SaveFinancialDetailsAsync(ProjectFinancialDetailsRequest r, CancellationToken ct) =>
        ExecuteAsync(r, async (p, token) =>
        {
            await RequirePermissionAsync(Permissions.Project.FinanceUpdate); var actor = await ActorAsync(token);
            if (r.CostBreakdown == null && r.AccountsReceivable == null) throw Invalid(MessageConstants.ProjectDossier.FinancialGroupRequired);
            if (r.CostBreakdown is { } cost)
            {
                CheckReportDate(cost.ReportDate);
                var items = cost.Items.ToDictionary(x => x.Category, x => x.Amount);
                p.CostBreakdowns.Add(new()
                {
                    ProjectId = p.Id,
                    ReportDate = cost.ReportDate!.Value,
                    RecordedAt = Now,
                    Personnel = items.GetValueOrDefault("PERSONNEL"),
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
            if (r.AccountsReceivable is { } ar)
            {
                CheckReportDate(ar.ReportDate);
                p.ARReports.Add(new()
                {
                    ProjectId = p.Id,
                    ReportDate = ar.ReportDate!.Value,
                    RecordedAt = Now,
                    Amount = ar.Amount,
                    Currency = p.Currency,
                    CreatedByUserId = actor,
                    ProjectRevision = p.Revision + 1,
                    ChangeSetId = operation.ChangeSetId,
                    Notes = ar.Notes
                });
            }
            return (p.Id, "RECORDED", null);
        }, ct);
    public Task<ProjectDossierMutationResponse> SaveDocumentAsync(ProjectDocumentRequest r, ulong? documentId, CancellationToken ct) =>
        ExecuteAsync(r, async (p, token) =>
        {
            var document = documentId.HasValue ? p.Documents.SingleOrDefault(d => d.Id == documentId)
                ?? throw new ProjectDossierException(404, MessageConstants.ProjectDossier.DocumentNotFound) : null;
            var fileId = r.FileAttachmentId ?? document?.FileAttachmentId;
            if (!fileId.HasValue) throw Invalid(MessageConstants.ProjectDossier.DocumentFileRequired);
            var file = await dossier.GetFileAsync(p.Id, fileId.Value, token)
                ?? throw new ProjectDossierException(404, MessageConstants.ProjectDossier.ProjectFileNotFound);
            if (document != null && document.FileAttachmentId != file.Id) throw Invalid(MessageConstants.ProjectDossier.DocumentFileImmutable);
            var type = r.Type ?? document?.Type ?? throw Invalid(MessageConstants.ProjectDossier.DocumentTypeRequired);
            var phaseId = r.Specifies(nameof(r.PhaseId)) ? r.PhaseId : document?.PhaseId;
            if (phaseId.HasValue && (type != ProjectDocumentType.ACCEPTANCE || !p.Phases.Any(x => x.Id == phaseId && !x.IsGeneralFinance)))
                throw Invalid(MessageConstants.ProjectDossier.DocumentPhaseInvalid);
            if (p.Documents.Any(d => d.FileAttachmentId == file.Id && d.Id != documentId))
                throw new ProjectDossierException(409, MessageConstants.ProjectDossier.FileAlreadyAttached);
            document ??= new ProjectDocument { ProjectId = p.Id, FileAttachmentId = file.Id, DisplayName = file.FileName };
            if (document.Id == 0) p.Documents.Add(document);
            document.Type = type; document.PhaseId = phaseId;
            if (r.Specifies(nameof(r.DisplayName))) document.DisplayName = string.IsNullOrWhiteSpace(r.DisplayName) ? file.FileName : r.DisplayName.Trim();
            if (r.Specifies(nameof(r.DocumentStatus))) document.DocumentStatus = r.DocumentStatus;
            if (r.Specifies(nameof(r.DocumentDate))) document.DocumentDate = r.DocumentDate;
            if (r.Specifies(nameof(r.Notes))) document.Notes = r.Notes;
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
