using System.Linq.Expressions;
using Application.Common.Extensions;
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

        return await ToResponsesAsync(subscriptions, cancellationToken);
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
            Items = await ToResponsesAsync(subscriptions, cancellationToken)
        };
    }

    public Task<HashSet<ulong>> GetClosedWonIdsAsync(IReadOnlyCollection<ulong> ids, CancellationToken cancellationToken) =>
        GetDbContext().CrmOpportunities
            .AsNoTracking()
            .Where(o => o.DeletedAt == null
                        && o.Stage == CrmPipelineStage.CLOSED_WON
                        && o.SaasSubscriptionId != null
                        && ids.Contains(o.SaasSubscriptionId.Value))
            .Select(o => o.SaasSubscriptionId!.Value)
            .ToHashSetAsync(cancellationToken);

    private async Task<List<SaasSubscriptionResponse>> ToResponsesAsync(
        List<SaasSubscription> subscriptions, CancellationToken cancellationToken)
    {
        var closedWonIds = await GetClosedWonIdsAsync(subscriptions.Select(s => s.Id).ToList(), cancellationToken);
        var partnerIds = subscriptions
            .Where(s => s.PartnerId.HasValue)
            .Select(s => s.PartnerId!.Value)
            .Distinct()
            .ToList();

        var contactsByPartner = partnerIds.Count > 0
            ? (await GetDbContext().PartnerContacts
                .AsNoTracking()
                .Where(c => partnerIds.Contains(c.PartnerId) && c.DeletedAt == null)
                .OrderBy(c => c.Name)
                .ThenBy(c => c.Id)
                .Select(c => new Application.Handlers.Partners.DTOs.PartnerContactResponse(
                    c.Id, c.PartnerId, c.Name, c.Title, c.Phone, c.Email, c.Notes, c.CreatedAt, c.LastModifiedAt))
                .ToListAsync(cancellationToken))
                .GroupBy(c => c.PartnerId)
                .ToDictionary(g => g.Key, g => g.ToList())
            : new Dictionary<ulong, List<Application.Handlers.Partners.DTOs.PartnerContactResponse>>();

        return subscriptions.Select(s =>
        {
            var response = SaasSubscriptionResponse.FromEntity(s);
            response.IsClosedWon = closedWonIds.Contains(s.Id);
            if (s.PartnerId.HasValue && contactsByPartner.TryGetValue(s.PartnerId.Value, out var contacts))
                response.Contacts = contacts;
            return response;
        }).ToList();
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
