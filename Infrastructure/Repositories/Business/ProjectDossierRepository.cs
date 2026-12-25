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
        .Include(p => p.ProjectContacts).ThenInclude(x => x.PartnerContact)
        .Include(p => p.CustomerPartner).ThenInclude(c => c!.Province).Include(p => p.ManagerUser)
        .Include(p => p.CostBreakdowns).Include(p => p.ARReports)
        .Include(p => p.Documents).ThenInclude(d => d.File)
        .Include(p => p.Resources);
    public Task<Project?> LoadAsync(ulong id, bool tracked, CancellationToken ct) =>
        LoadProjectAsync(tracked ? ReportingProjects.AsTracking() : ReportingProjects.AsNoTracking(), id, resolveSalesUsers: !tracked, ct);

    public async Task<Project?> LoadOverviewAsync(ulong id, CancellationToken ct)
    {
        // Keep the root revision and milestone dates in the same snapshot across the split queries.
        await using var transaction = await db.Database.BeginTransactionAsync(IsolationLevel.RepeatableRead, ct);
        var project = await LoadProjectAsync(ReportingProjects.AsNoTracking().Include(p => p.Phases).ThenInclude(p => p.Milestones),
            id, resolveSalesUsers: true, ct);
        await transaction.CommitAsync(ct);
        return project;
    }

    public Task<ProjectPhase?> LoadPhaseTimelineAsync(ulong projectId, ulong phaseId, CancellationToken ct) =>
        db.ProjectPhases.AsNoTracking().AsSingleQuery()
            .Include(phase => phase.Project)
            .Include(phase => phase.Milestones)
            .FirstOrDefaultAsync(phase => phase.ProjectId == projectId && phase.Id == phaseId && !phase.IsGeneralFinance, ct);

    public Task LoadMilestonesAsync(ProjectPhase phase, CancellationToken ct) =>
        db.Entry(phase).Collection(p => p.Milestones).LoadAsync(ct);

    private async Task<Project?> LoadProjectAsync(IQueryable<Project> query, ulong id, bool resolveSalesUsers, CancellationToken ct)
    {
        var p = await query.FirstOrDefaultAsync(p => p.Id == id, ct);
        if (p != null)
        {
            if (resolveSalesUsers && p.SalesAccounts.Count > 0)
            {
                var ids = p.SalesAccounts.Select(s => s.UserId).ToList();
                var users = await db.Users.IgnoreQueryFilters().AsNoTracking().Where(u => ids.Contains(u.Id)).ToDictionaryAsync(u => u.Id, ct);
                foreach (var link in p.SalesAccounts) if (users.TryGetValue(link.UserId, out var user)) link.User = user;
            }

            if (p.Resources.Count > 0)
            {
                var roleIds = p.Resources.Select(r => r.ResourceRoleId).Distinct().ToList();
                var roleQuery = db.ResourceRoles.IgnoreQueryFilters().Where(r => roleIds.Contains(r.Id));
                if (resolveSalesUsers) roleQuery = roleQuery.AsNoTracking();
                var roles = await roleQuery.ToDictionaryAsync(r => r.Id, ct);
                foreach (var res in p.Resources)
                {
                    if (roles.TryGetValue(res.ResourceRoleId, out var role))
                        res.ResourceRole = role;
                }
            }
        }
        return p;
    }
    public async Task<List<Project>> QueryAsync(global::System.Linq.Expressions.Expression<Func<Project, bool>> predicate, CancellationToken ct)
    {
        var list = await ReportingProjects.AsNoTracking().Where(predicate).ToListAsync(ct);
        await HydrateResourceRolesAsync(list, ct);
        return list;
    }
    public async Task<List<Project>> LoadCustomerProjectsAsync(ulong id, CancellationToken ct)
    {
        var list = await ReportingProjects.AsNoTracking().Where(p => p.CustomerPartnerId == id).ToListAsync(ct);
        await HydrateResourceRolesAsync(list, ct);
        return list;
    }
    private async Task HydrateResourceRolesAsync(List<Project> projects, CancellationToken ct)
    {
        var roleIds = projects.SelectMany(p => p.Resources).Select(r => r.ResourceRoleId).Distinct().ToList();
        if (roleIds.Count == 0) return;
        var roles = await db.ResourceRoles.IgnoreQueryFilters().AsNoTracking()
            .Where(r => roleIds.Contains(r.Id))
            .ToDictionaryAsync(r => r.Id, ct);
        foreach (var res in projects.SelectMany(p => p.Resources))
        {
            if (roles.TryGetValue(res.ResourceRoleId, out var role))
                res.ResourceRole = role;
        }
    }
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

    public async Task<(bool Success, string? Error)> SyncContactsAsync(Project project, ulong[] ids, CancellationToken ct)
    {
        if (ids.Length > 0)
        {
            if (!project.CustomerPartnerId.HasValue)
                return (false, "Vui lòng chọn khách hàng cho dự án trước khi gắn người liên hệ.");

            var numericIds = ids.Select(x => checked((long)x)).Distinct().Order().ToArray();
            var customerId = checked((long)project.CustomerPartnerId.Value);
            var validIds = await db.PartnerContacts
                .FromSql($"SELECT * FROM partner_contacts WHERE id = ANY ({numericIds}) AND partner_id = {customerId} AND deleted_at IS NULL ORDER BY id FOR SHARE")
                .Select(x => x.Id)
                .ToListAsync(ct);

            if (validIds.Count != numericIds.Length)
                return (false, "Một hoặc nhiều người liên hệ không tồn tại hoặc không thuộc khách hàng của dự án.");
        }

        var existing = await db.ProjectContacts
            .Where(x => x.ProjectId == project.Id)
            .ToListAsync(ct);

        var wanted = ids.ToHashSet();
        var toRemove = existing.Where(x => !wanted.Contains(x.PartnerContactId)).ToList();
        if (toRemove.Count > 0)
        {
            db.ProjectContacts.RemoveRange(toRemove);
            foreach (var rem in toRemove)
                project.ProjectContacts.Remove(rem);
        }

        var existingIds = existing.Select(x => x.PartnerContactId).ToHashSet();
        foreach (var id in wanted.Except(existingIds))
        {
            var created = new ProjectContact
            {
                ProjectId = project.Id,
                PartnerContactId = id,
                CreatedAt = DateTime.UtcNow
            };
            db.ProjectContacts.Add(created);
            if (!project.ProjectContacts.Contains(created))
                project.ProjectContacts.Add(created);
        }

        return (true, null);
    }
    public async Task<(bool Success, string? Error)> SyncResourcesAsync(
        Project project,
        IReadOnlyList<(ulong ResourceRoleId, int Quantity, decimal? UnitCostOverride, string? Notes)> items,
        CancellationToken ct)
    {
        var existing = await db.ProjectResources
            .Where(x => x.ProjectId == project.Id)
            .ToListAsync(ct);
        var existingByRole = existing.ToDictionary(x => x.ResourceRoleId);

        var numericIds = items.Select(x => checked((long)x.ResourceRoleId)).Distinct().Order().ToArray();
        var rolesById = new Dictionary<ulong, ResourceRole>();
        if (numericIds.Length > 0)
        {
            var roles = await db.ResourceRoles
                .FromSql($"SELECT * FROM resource_roles WHERE id = ANY ({numericIds}) AND deleted_at IS NULL ORDER BY id FOR SHARE")
                .ToListAsync(ct);
            rolesById = roles.ToDictionary(r => r.Id);

            foreach (var item in items)
            {
                if (!rolesById.TryGetValue(item.ResourceRoleId, out var role))
                    return (false, $"Vai trò nhân sự (ID {item.ResourceRoleId}) không tồn tại hoặc đã bị xóa.");
                if (!role.IsActive && !existingByRole.ContainsKey(item.ResourceRoleId))
                    return (false, $"Vai trò nhân sự '{role.Name}' đang tạm ngừng hoạt động.");
            }
        }

        var wantedIds = items.Select(x => x.ResourceRoleId).ToHashSet();
        var toRemove = existing.Where(x => !wantedIds.Contains(x.ResourceRoleId)).ToList();
        if (toRemove.Count > 0)
        {
            db.ProjectResources.RemoveRange(toRemove);
            foreach (var rem in toRemove) project.Resources.Remove(rem);
        }

        foreach (var item in items)
        {
            var role = rolesById[item.ResourceRoleId];
            if (existingByRole.TryGetValue(item.ResourceRoleId, out var row))
            {
                row.Quantity = item.Quantity;
                row.UnitCostOverride = item.UnitCostOverride;
                row.Notes = item.Notes;
                row.ResourceRole = role;
                if (!project.Resources.Any(r => r.ResourceRoleId == item.ResourceRoleId))
                    project.Resources.Add(row);
            }
            else
            {
                var created = new ProjectResource
                {
                    ProjectId = project.Id,
                    ResourceRoleId = item.ResourceRoleId,
                    Quantity = item.Quantity,
                    UnitCostOverride = item.UnitCostOverride,
                    Notes = item.Notes,
                    ResourceRole = role
                };
                db.ProjectResources.Add(created);
                // EF already links it to a tracked project; adding it twice doubles headcount and personnel cost.
                if (!project.Resources.Contains(created))
                    project.Resources.Add(created);
            }
        }

        return (true, null);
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
