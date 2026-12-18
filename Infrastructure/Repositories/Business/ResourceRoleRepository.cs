using Application.Interfaces.Repositories.Business;
using Domain.Entities.Business;
using Infrastructure.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.ChangeTracking;

namespace Infrastructure.Repositories.Business;

public class ResourceRoleRepository(IDbContextResolver dbContextResolver)
    : BaseRepository<ResourceRole>(dbContextResolver), IResourceRoleRepository
{
    public override void Remove(ResourceRole entity)
    {
        var tracker = GetDbContext().ChangeTracker;
        var originalTiming = tracker.CascadeDeleteTiming;
        tracker.CascadeDeleteTiming = CascadeTiming.OnSaveChanges;
        try { base.Remove(entity); }
        finally { tracker.CascadeDeleteTiming = originalTiming; }
    }

    public async Task<bool> CodeExistsAsync(string code, ulong? excludeId = null, CancellationToken cancellationToken = default)
    {
        using var scope = GetDbContext().DisableSoftDelete();
        return await AnyAsync(
            x => x.Code == code && (!excludeId.HasValue || x.Id != excludeId.Value),
            cancellationToken);
    }

    public async Task<bool> AnyIncludingDeletedAsync(CancellationToken cancellationToken = default)
    {
        using var scope = GetDbContext().DisableSoftDelete();
        return await GetDbContext().ResourceRoles.AnyAsync(cancellationToken);
    }

    public Task<ResourceRole?> GetForUpdateAsync(ulong id, CancellationToken cancellationToken = default) =>
        GetDbContext().ResourceRoles
            .FromSql($"SELECT * FROM resource_roles WHERE id = {checked((long)id)} AND deleted_at IS NULL FOR UPDATE")
            .FirstOrDefaultAsync(cancellationToken);

    public Task<Dictionary<ulong, int>> GetActiveProjectCountsAsync(CancellationToken cancellationToken = default) =>
        GetDbContext().ProjectResources.AsNoTracking()
            .Where(x => x.Quantity > 0 && x.Project.DeletedAt == null)
            .GroupBy(x => x.ResourceRoleId)
            .Select(g => new { RoleId = g.Key, Count = g.Count() })
            .ToDictionaryAsync(x => x.RoleId, x => x.Count, cancellationToken);

    public Task<bool> HasAssignedActiveProjectsAsync(ulong roleId, CancellationToken cancellationToken = default) =>
        GetDbContext().ProjectResources.AsNoTracking()
            .AnyAsync(x => x.ResourceRoleId == roleId && x.Quantity > 0 && x.Project.DeletedAt == null, cancellationToken);

    public Task<List<ulong>> GetAffectedProjectIdsForDefaultCostChangeAsync(ulong roleId, CancellationToken cancellationToken = default) =>
        GetDbContext().ProjectResources.AsNoTracking()
            .Where(x => x.ResourceRoleId == roleId && x.UnitCostOverride == null && x.Quantity > 0 && x.Project.DeletedAt == null)
            .Select(x => x.ProjectId)
            .Distinct()
            .OrderBy(id => id)
            .ToListAsync(cancellationToken);

    public Task<List<ResourceRole>> GetByCodesAsync(IEnumerable<string> codes, CancellationToken cancellationToken = default)
    {
        var list = codes.Distinct(StringComparer.OrdinalIgnoreCase).ToList();
        return GetDbContext().ResourceRoles.AsNoTracking()
            .Where(r => list.Contains(r.Code))
            .OrderBy(r => r.SortOrder).ThenBy(r => r.Id)
            .ToListAsync(cancellationToken);
    }
}
