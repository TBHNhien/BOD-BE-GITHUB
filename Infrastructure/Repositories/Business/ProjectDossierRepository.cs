using System.Data;
using Application.Interfaces.Repositories.Business;
using Domain.Entities.Business;
using Domain.Entities.System;
using Domain.Enums;
using Infrastructure.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
namespace Infrastructure.Repositories.Business;

public class ProjectDossierRepository(MebiCoreDbContext db) : IProjectDossierRepository
{
    private IQueryable<Project> ReportingProjects => db.Projects.AsSplitQuery()
        .Include(p => p.Contract).ThenInclude(c => c!.ValueReports)
        .Include(p => p.Phases).ThenInclude(p => p.Finances)
        .Include(p => p.Phases).ThenInclude(p => p.ProgressReports)
        .Include(p => p.ProgressHistories).Include(p => p.SalesAccounts)
        .Include(p => p.ProjectIndustries).ThenInclude(p => p.Industry)
        .Include(p => p.ProjectProducts).ThenInclude(p => p.Product)
        .Include(p => p.Configuration).Include(p => p.ProjectPartners).ThenInclude(x => x.Partner)
        .Include(p => p.CustomerPartner).ThenInclude(c => c!.Province).Include(p => p.ManagerUser)
        .Include(p => p.CostBreakdowns).Include(p => p.ARReports)
        .Include(p => p.Documents).ThenInclude(d => d.File);
    public Task<Project?> LoadAsync(ulong id, bool tracked, CancellationToken ct) =>
        LoadProjectAsync(tracked ? ReportingProjects.AsTracking() : ReportingProjects.AsNoTracking(), id, resolveSalesUsers: !tracked, ct);

    public async Task<Project?> LoadOverviewAsync(ulong id, CancellationToken ct)
    {
        // Keep the root revision and milestone dates in the same snapshot across the split queries.
        await using var transaction = await db.Database.BeginTransactionAsync(IsolationLevel.RepeatableRead, ct);
        var project = await LoadProjectAsync(ReportingProjects.AsNoTracking().Include(p => p.Milestones), id, resolveSalesUsers: true, ct);
        await transaction.CommitAsync(ct);
        return project;
    }

    public Task LoadMilestonesAsync(Project project, CancellationToken ct) =>
        db.Entry(project).Collection(p => p.Milestones).LoadAsync(ct);

    private async Task<Project?> LoadProjectAsync(IQueryable<Project> query, ulong id, bool resolveSalesUsers, CancellationToken ct)
    {
        var p = await query.FirstOrDefaultAsync(p => p.Id == id, ct);
        if (p != null && resolveSalesUsers && p.SalesAccounts.Count > 0)
        {
            var ids = p.SalesAccounts.Select(s => s.UserId).ToList();
            var users = await db.Users.IgnoreQueryFilters().AsNoTracking().Where(u => ids.Contains(u.Id)).ToDictionaryAsync(u => u.Id, ct);
            foreach (var link in p.SalesAccounts) if (users.TryGetValue(link.UserId, out var user)) link.User = user;
        }
        return p;
    }
    public Task<List<Project>> QueryAsync(global::System.Linq.Expressions.Expression<Func<Project, bool>> predicate, CancellationToken ct) => ReportingProjects.AsNoTracking().Where(predicate).ToListAsync(ct);
    public Task<List<Project>> LoadCustomerProjectsAsync(ulong id, CancellationToken ct) =>
        ReportingProjects.AsNoTracking().Where(p => p.CustomerPartnerId == id).ToListAsync(ct);
    public Task<bool> UserExistsAsync(ulong id, CancellationToken ct) => db.Users.AnyAsync(u => u.Id == id, ct);
    public async Task<bool> SyncSalesAsync(Project project, ulong[] ids, CancellationToken ct)
    {
        var numericIds = ids.Select(x => checked((long)x)).Order().ToArray();
        var users = numericIds.Length == 0 ? [] : await db.Users
            .FromSql($"SELECT * FROM \"AspNetUsers\" WHERE id = ANY ({numericIds}) AND deleted_at IS NULL ORDER BY id FOR SHARE")
            .Select(x => x.Id).ToListAsync(ct);
        if (users.Count != ids.Length) return false;
        var old = await db.ProjectSalesAccounts.Where(x => x.ProjectId == project.Id).ToListAsync(ct);
        db.ProjectSalesAccounts.RemoveRange(old.Where(x => !ids.Contains(x.UserId)));
        foreach (var id in ids.Except(old.Select(x => x.UserId)))
            project.SalesAccounts.Add(new() { UserId = id, CreatedAt = DateTime.UtcNow });
        return true;
    }
    public Task<FileAttachment?> GetFileAsync(ulong projectId, ulong fileId, CancellationToken ct) => db.FileAttachments
        .FirstOrDefaultAsync(f => f.Id == fileId && f.OwnerProjectId == projectId && f.AccessScope == FileAccessScope.PROJECT_PRIVATE, ct);
    public Task<bool> IsAttachedFileAsync(ulong projectId, ulong fileId, CancellationToken ct) =>
        db.ProjectDocuments.AnyAsync(d => d.ProjectId == projectId && d.FileAttachmentId == fileId, ct);
    public Task<ProjectDocument?> GetDocumentAsync(ulong projectId, ulong id, bool tracked, CancellationToken ct) =>
        (tracked ? db.ProjectDocuments.AsTracking() : db.ProjectDocuments.AsNoTracking())
        .Include(d => d.File).FirstOrDefaultAsync(d => d.ProjectId == projectId && d.Id == id, ct);
    public Task<ProjectDocumentUploadBatch?> GetUploadBatchAsync(ulong projectId, Guid operationId, CancellationToken ct) => db.ProjectDocumentUploadBatches.AsNoTracking().FirstOrDefaultAsync(b => b.ProjectId == projectId && b.OperationId == operationId, ct);
    public void AddUploadBatch(ProjectDocumentUploadBatch batch) => db.ProjectDocumentUploadBatches.Add(batch);
    public Task SaveAsync(CancellationToken ct) => db.SaveChangesAsync(ct);
    public void RemoveDocument(ProjectDocument document) => db.ProjectDocuments.Remove(document);
}
