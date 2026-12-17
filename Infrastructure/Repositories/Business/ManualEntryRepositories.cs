using System.Linq.Expressions;
using Application.Common.Extensions;
using Application.Handlers.PlannedExpenses.DTOs;
using Application.Handlers.SaasSubscriptions.DTOs;
using Application.Interfaces.Paginate;
using Application.Interfaces.Repositories.Business;
using Domain.Entities.Business;
using Domain.Enums;
using Infrastructure.EntityFrameworkCore;
using Infrastructure.Paginate;
using Microsoft.EntityFrameworkCore;

namespace Infrastructure.Repositories.Business;

public class MonthlyMetricSheetRepository(IDbContextResolver dbContextResolver)
    : BaseRepository<MonthlyMetricSheet>(dbContextResolver), IMonthlyMetricSheetRepository
{
    public async Task<MonthlyMetricSheet?> GetForUpdateAsync(
        DateOnly periodStart, MonthlyMetricSection section, CancellationToken cancellationToken)
    {
        var sectionCode = section.ToString();
        var sheet = await GetDbContext().MonthlyMetricSheets
            .FromSql($"SELECT * FROM monthly_metric_sheets WHERE period_start = {periodStart} AND section = {sectionCode} FOR UPDATE")
            .FirstOrDefaultAsync(cancellationToken);
        if (sheet != null)
            await GetDbContext().Entry(sheet).Collection(x => x.Values).LoadAsync(cancellationToken);
        return sheet;
    }

    public void MarkModified(MonthlyMetricSheet sheet)
    {
        var entry = GetDbContext().Entry(sheet);
        if (entry.State == EntityState.Unchanged)
            entry.State = EntityState.Modified;
    }

    public Task<List<MonthlyMetricSheet>> GetRangeAsync(
        DateOnly from, DateOnly to, MonthlyMetricSection? section, CancellationToken cancellationToken) =>
        GetDbContext().MonthlyMetricSheets
            .AsNoTracking()
            .Include(x => x.Values)
            .Where(x => x.PeriodStart >= from && x.PeriodStart <= to && (section == null || x.Section == section))
            .OrderBy(x => x.PeriodStart).ThenBy(x => x.Section)
            .ToListAsync(cancellationToken);

    public async Task<Dictionary<string, decimal>> GetLatestValuesByMetricCodesAsync(
        MonthlyMetricSection section,
        IReadOnlyCollection<string> metricCodes,
        CancellationToken cancellationToken)
    {
        if (metricCodes.Count == 0)
            return [];

        var rows = await GetDbContext().MonthlyMetricSheets
            .AsNoTracking()
            .Where(s => s.Section == section)
            .SelectMany(s => s.Values
                .Where(v => metricCodes.Contains(v.MetricCode))
                .Select(v => new { v.MetricCode, s.PeriodStart, v.Value }))
            .ToListAsync(cancellationToken);

        return rows
            .GroupBy(x => x.MetricCode, StringComparer.Ordinal)
            .ToDictionary(
                g => g.Key,
                g => g.OrderByDescending(x => x.PeriodStart).First().Value,
                StringComparer.Ordinal);
    }
}

public class PlannedExpenseRepository(IDbContextResolver dbContextResolver)
    : BaseRepository<PlannedExpense>(dbContextResolver), IPlannedExpenseRepository
{
    public Task<PlannedExpense?> GetForUpdateAsync(ulong id, CancellationToken cancellationToken) =>
        GetDbContext().PlannedExpenses
            .FromSql($"SELECT * FROM planned_expenses WHERE id = {checked((long)id)} AND deleted_at IS NULL FOR UPDATE")
            .FirstOrDefaultAsync(cancellationToken);

    public async Task<List<PlannedExpenseResponse>> GetListForReportingAsync(
        Expression<Func<PlannedExpense, bool>> predicate, CancellationToken cancellationToken)
    {
        // Keep expenses whose category was deleted later, but never a deleted expense.
        using var scope = GetDbContext().DisableSoftDelete();
        return await GetAllAsync<PlannedExpenseResponse>(
            predicate: predicate.AndAlso(x => x.DeletedAt == null),
            orderBy: q => q.OrderBy(x => x.DueDate).ThenBy(x => x.Id),
            asNoTracking: true, cancellationToken: cancellationToken);
    }
}

public class PaymentMilestoneRepository(IDbContextResolver dbContextResolver)
    : BaseRepository<PaymentMilestone>(dbContextResolver), IPaymentMilestoneRepository
{
    public Task<PaymentMilestone?> GetForUpdateAsync(ulong id, CancellationToken cancellationToken) =>
        GetDbContext().PaymentMilestones
            .FromSql($"SELECT * FROM payment_milestones WHERE id = {checked((long)id)} AND deleted_at IS NULL FOR UPDATE")
            .FirstOrDefaultAsync(cancellationToken);
}

public class SaasSubscriptionRepository(IDbContextResolver dbContextResolver)
    : BaseRepository<SaasSubscription>(dbContextResolver), ISaasSubscriptionRepository
{
    public Task<SaasSubscription?> GetForUpdateAsync(ulong id, CancellationToken cancellationToken) =>
        GetDbContext().SaasSubscriptions
            .FromSql($"SELECT * FROM saas_subscriptions WHERE id = {checked((long)id)} AND deleted_at IS NULL FOR UPDATE")
            .FirstOrDefaultAsync(cancellationToken);

    public Task<List<SaasSubscription>> GetProjectLinksForUpdateAsync(
        ulong projectId, ulong[] subscriptionIds, CancellationToken cancellationToken)
    {
        var ids = subscriptionIds.Select(id => checked((long)id)).ToArray();
        // Lock current and requested rows in the same order for all projects before validating ownership.
        return GetDbContext().SaasSubscriptions
            .FromSql($"""
                SELECT * FROM saas_subscriptions
                WHERE deleted_at IS NULL AND (project_id = {checked((long)projectId)} OR id = ANY ({ids}))
                ORDER BY id FOR UPDATE
                """)
            .ToListAsync(cancellationToken);
    }

    public async Task<List<SaasSubscriptionResponse>> GetListForReportingAsync(
        Expression<Func<SaasSubscription, bool>> predicate, CancellationToken cancellationToken)
    {
        // Keep subscriptions whose partner, product or category was deleted later, but never a deleted subscription.
        using var scope = GetDbContext().DisableSoftDelete();
        var subscriptions = await GetDbContext().SaasSubscriptions
            .AsNoTracking()
            .AsSplitQuery()
            .Include(x => x.Partner)
            .Include(x => x.Product)
            .Include(x => x.SaasCategory)
            .Where(predicate.AndAlso(x => x.DeletedAt == null))
            .OrderByDescending(x => x.StartDate)
            .ThenByDescending(x => x.Id)
            .ToListAsync(cancellationToken);

        return subscriptions.Select(s => SaasSubscriptionResponse.FromEntity(s)).ToList();
    }

    public async Task<IPaginate<SaasSubscriptionResponse>> GetPagedForReportingAsync(
        Expression<Func<SaasSubscription, bool>> predicate, int page, int pageSize, CancellationToken cancellationToken)
    {
        // Keep subscriptions whose partner, product or category was deleted later, but never a deleted subscription.
        using var scope = GetDbContext().DisableSoftDelete();
        var filtered = GetDbContext().SaasSubscriptions
            .AsNoTracking()
            .Where(predicate.AndAlso(x => x.DeletedAt == null));

        var total = await filtered.CountAsync(cancellationToken);
        var subscriptions = await filtered
            .AsSplitQuery()
            .Include(x => x.Partner)
            .Include(x => x.Product)
            .Include(x => x.SaasCategory)
            .OrderByDescending(x => x.StartDate)
            .ThenByDescending(x => x.Id)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync(cancellationToken);

        return new Paginate<SaasSubscriptionResponse>
        {
            Page = page,
            Size = pageSize,
            Total = total,
            TotalPages = pageSize > 0 ? (int)Math.Ceiling(total / (double)pageSize) : 0,
            Items = subscriptions.Select(s => SaasSubscriptionResponse.FromEntity(s)).ToList()
        };
    }

    public async Task<Partner?> GetPartnerByIdIncludingDeletedAsync(ulong id, CancellationToken cancellationToken)
    {
        using var scope = GetDbContext().DisableSoftDelete();
        return await GetDbContext().Partners
            .AsNoTracking()
            .FirstOrDefaultAsync(x => x.Id == id, cancellationToken);
    }

    public async Task<Product?> GetProductByIdIncludingDeletedAsync(ulong id, CancellationToken cancellationToken)
    {
        using var scope = GetDbContext().DisableSoftDelete();
        return await GetDbContext().Products
            .AsNoTracking()
            .FirstOrDefaultAsync(x => x.Id == id, cancellationToken);
    }
}
