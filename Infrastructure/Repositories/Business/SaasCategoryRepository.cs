using System.Linq.Expressions;
using Application.Common.Extensions;
using Application.Handlers.SaasCategories.DTOs;
using Application.Interfaces.Repositories.Business;
using Domain.Entities.Business;
using Infrastructure.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.ChangeTracking;

namespace Infrastructure.Repositories.Business;

public class SaasCategoryRepository(IDbContextResolver dbContextResolver)
    : BaseRepository<SaasCategory>(dbContextResolver), ISaasCategoryRepository
{
    public override void Remove(SaasCategory entity)
    {
        var tracker = GetDbContext().ChangeTracker;
        var originalTiming = tracker.CascadeDeleteTiming;
        tracker.CascadeDeleteTiming = CascadeTiming.OnSaveChanges;
        try { base.Remove(entity); }
        finally { tracker.CascadeDeleteTiming = originalTiming; }
    }

    public async Task<bool> CodeExistsAsync(string code, CancellationToken cancellationToken = default)
    {
        using var scope = GetDbContext().DisableSoftDelete();
        return await AnyAsync(x => x.Code == code, cancellationToken);
    }

    public Task<SaasCategory?> GetForUpdateAsync(ulong id, CancellationToken cancellationToken) =>
        GetDbContext().SaasCategories
            .FromSql($"SELECT * FROM saas_categories WHERE id = {checked((long)id)} AND deleted_at IS NULL FOR UPDATE")
            .FirstOrDefaultAsync(cancellationToken);

    public async Task<SaasCategory?> GetByIdIncludingDeletedAsync(ulong id, CancellationToken cancellationToken)
    {
        using var scope = GetDbContext().DisableSoftDelete();
        return await GetDbContext().SaasCategories
            .AsNoTracking()
            .Include(x => x.Product)
            .FirstOrDefaultAsync(x => x.Id == id, cancellationToken);
    }

    public async Task<SaasCategory?> GetActiveByIdAsync(ulong id, CancellationToken cancellationToken)
    {
        using var scope = GetDbContext().DisableSoftDelete();
        return await GetDbContext().SaasCategories
            .AsNoTracking()
            .Include(x => x.Product)
            .FirstOrDefaultAsync(x => x.Id == id && x.DeletedAt == null && x.IsActive, cancellationToken);
    }

    public async Task<bool> HasSubscriptionsAsync(ulong id, CancellationToken cancellationToken)
    {
        using var scope = GetDbContext().DisableSoftDelete();
        return await GetDbContext().SaasSubscriptions
            .AnyAsync(s => s.SaasCategoryId == id, cancellationToken);
    }

    public async Task<List<SaasCategoryResponse>> GetListForReportingAsync(
        Expression<Func<SaasCategory, bool>> predicate, CancellationToken cancellationToken)
    {
        using var scope = GetDbContext().DisableSoftDelete();
        var categories = await GetDbContext().SaasCategories
            .AsNoTracking()
            .Include(x => x.Product)
            .Where(predicate.AndAlso(x => x.DeletedAt == null))
            .OrderBy(x => x.SortOrder)
            .ThenBy(x => x.Name)
            .ThenBy(x => x.Id)
            .ToListAsync(cancellationToken);

        return categories.Select(SaasCategoryResponse.FromEntity).ToList();
    }

    public async Task<SaasCategoryResponse?> GetDetailsForReportingAsync(ulong id, CancellationToken cancellationToken)
    {
        using var scope = GetDbContext().DisableSoftDelete();
        var category = await GetDbContext().SaasCategories
            .AsNoTracking()
            .Include(x => x.Product)
            .FirstOrDefaultAsync(x => x.Id == id && x.DeletedAt == null, cancellationToken);

        return category == null ? null : SaasCategoryResponse.FromEntity(category);
    }
}
