using System.Linq.Expressions;
using Application.Common.Extensions;
using Application.Handlers.SaasCategories.DTOs;
using Application.Interfaces.Repositories.Business;
using Application.Interfaces.Services;
using Domain.Entities.Business;
using Domain.Enums;
using Infrastructure.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.ChangeTracking;

namespace Infrastructure.Repositories.Business;

public class SaasCategoryRepository(
    IDbContextResolver dbContextResolver,
    IDateTimeService dateTimeService)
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

        var usageCounts = await GetActiveUsageCountsAsync(
            categories.Select(c => c.Id).ToList(),
            cancellationToken);

        return categories
            .Select(c =>
            {
                var (customerCount, accountCount) = usageCounts.GetValueOrDefault(c.Id);
                return SaasCategoryResponse.FromEntity(c, customerCount, accountCount);
            })
            .ToList();
    }

    public async Task<SaasCategoryResponse?> GetDetailsForReportingAsync(ulong id, CancellationToken cancellationToken)
    {
        using var scope = GetDbContext().DisableSoftDelete();
        var category = await GetDbContext().SaasCategories
            .AsNoTracking()
            .Include(x => x.Product)
            .FirstOrDefaultAsync(x => x.Id == id && x.DeletedAt == null, cancellationToken);

        if (category == null)
            return null;

        var usageCounts = await GetActiveUsageCountsAsync([category.Id], cancellationToken);
        var (customerCount, accountCount) = usageCounts.GetValueOrDefault(category.Id);
        return SaasCategoryResponse.FromEntity(category, customerCount, accountCount);
    }

    private async Task<Dictionary<ulong, (int CustomerCount, int AccountCount)>> GetActiveUsageCountsAsync(
        IReadOnlyCollection<ulong> categoryIds,
        CancellationToken cancellationToken)
    {
        if (categoryIds.Count == 0)
            return [];

        var today = DateOnly.FromDateTime(dateTimeService.SeaNow);
        var operationalStatuses = SaasSubscriptionStatusExtensions.OperationalStatuses;

        var rows = await GetDbContext().SaasSubscriptions
            .AsNoTracking()
            .Where(s => s.DeletedAt == null
                        && s.SaasCategoryId.HasValue
                        && categoryIds.Contains(s.SaasCategoryId.Value)
                        && operationalStatuses.Contains(s.Status)
                        && s.StartDate <= today
                        && (s.EndDate == null || s.EndDate >= today))
            .Select(s => new { CategoryId = s.SaasCategoryId!.Value, s.PartnerId, s.CustomerName, s.AccountCount })
            .ToListAsync(cancellationToken);

        return rows
            .GroupBy(r => r.CategoryId)
            .ToDictionary(
                g => g.Key,
                g => (
                    CustomerCount: g.Select(r => r.PartnerId.HasValue
                            ? $"P:{r.PartnerId.Value}"
                            : string.IsNullOrWhiteSpace(r.CustomerName)
                                ? null
                                : $"N:{r.CustomerName.Trim().ToLowerInvariant()}")
                        .Where(k => k != null)
                        .Distinct()
                        .Count(),
                    AccountCount: g.Sum(r => r.AccountCount ?? 0)
                ));
    }
}
