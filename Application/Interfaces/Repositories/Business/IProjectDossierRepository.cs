using Domain.Entities.Business;
using Domain.Entities.System;
namespace Application.Interfaces.Repositories.Business;

public interface IProjectDossierRepository
{
    Task<List<Project>> QueryAsync(global::System.Linq.Expressions.Expression<Func<Project, bool>> predicate, CancellationToken ct);
    Task<Project?> LoadAsync(ulong projectId, bool tracked, CancellationToken ct);
    Task<Project?> LoadOverviewAsync(ulong projectId, CancellationToken ct);
    Task<ProjectPhase?> LoadPhaseTimelineAsync(ulong projectId, ulong phaseId, CancellationToken ct);
    Task LoadMilestonesAsync(ProjectPhase phase, CancellationToken ct);
    Task<List<Project>> LoadCustomerProjectsAsync(ulong customerId, CancellationToken ct);
    Task<bool> UserExistsAsync(ulong userId, CancellationToken ct);
    Task<bool> SyncSalesAsync(Project project, ulong[] ids, CancellationToken ct);
    Task<(bool Success, string? Error)> SyncContactsAsync(Project project, ulong[] ids, CancellationToken ct);
    Task<(bool Success, string? Error)> SyncResourcesAsync(
        Project project,
        IReadOnlyList<(ulong ResourceRoleId, int Quantity, decimal? UnitCostOverride, string? Notes)> items,
        CancellationToken ct);
    Task<FileAttachment?> GetFileAsync(ulong projectId, ulong fileId, CancellationToken ct);
    Task<bool> IsAttachedFileAsync(ulong projectId, ulong fileId, CancellationToken ct);
    Task<ProjectDocument?> GetDocumentAsync(ulong projectId, ulong documentId, bool tracked, CancellationToken ct);
    Task<ProjectDocumentUploadBatch?> GetUploadBatchAsync(ulong projectId, Guid operationId, CancellationToken ct);
    void AddUploadBatch(ProjectDocumentUploadBatch batch);
    Task SaveAsync(CancellationToken ct);
    void RemoveDocument(ProjectDocument document);
}
