using Application.Handlers.Projects.Services;
using Application.Common.Extensions;
using Application.Common.Helpers;
using Application.Handlers.Industries.DTOs;
using Application.Handlers.Products.DTOs;
using Application.Handlers.Products.Queries.GetProductAnalytics;
using Application.Interfaces.Repositories.Business;
using Domain.Entities.Business;
using Domain.Enums;
using Infrastructure.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;

namespace Infrastructure.Repositories.Business;

public class ProductRepository(IDbContextResolver dbContextResolver)
    : BaseRepository<Product>(dbContextResolver), IProductRepository
{
    public Task<List<ProductPartnerResponse>> GetProductPartnersAsync(
        ulong productId, CancellationToken cancellationToken) =>
        GetDbContext().ProductPartners.AsNoTracking()
            .Where(link => link.ProductId == productId)
            .OrderBy(link => link.PartnerId).ThenBy(link => link.RelationType)
            .Select(link => new ProductPartnerResponse(
                link.PartnerId, link.Partner.Code, link.Partner.Name, link.RelationType, link.Notes))
            .ToListAsync(cancellationToken);

    // Called inside the caller's transaction, after locking an existing Product for update.
    // A new Product is attached only after every target has been validated.
    public async Task<bool> SyncPartnerLinksAsync(
        Product product, ProductPartnerLinkRequest[] items, CancellationToken cancellationToken)
    {
        var db = GetDbContext();
        var partnerIds = items.Select(item => checked((long)item.PartnerId)).Distinct().ToArray();
        if (partnerIds.Length > 0)
        {
            var existingIds = await db.Partners
                .FromSql($"SELECT * FROM partners WHERE id = ANY ({partnerIds}) AND deleted_at IS NULL ORDER BY id FOR SHARE")
                .Select(partner => partner.Id)
                .ToListAsync(cancellationToken);
            if (existingIds.Count != partnerIds.Length)
                return false;
        }

        var existingLinks = product.Id == 0
            ? new Dictionary<(ulong, string), ProductPartner>()
            : await db.ProductPartners.Where(link => link.ProductId == product.Id)
                .ToDictionaryAsync(link => (link.PartnerId, link.RelationType), cancellationToken);

        foreach (var item in items)
        {
            if (existingLinks.Remove((item.PartnerId, item.RelationType), out var link))
                link.Notes = item.Notes;
            else
                product.ProductPartners.Add(new ProductPartner
                {
                    PartnerId = item.PartnerId,
                    RelationType = item.RelationType,
                    Notes = item.Notes
                });
        }

        db.ProductPartners.RemoveRange(existingLinks.Values);
        return true;
    }

    public async Task<Product?> GetForUpdateAsync(
        ulong id, bool includeIndustries, CancellationToken cancellationToken)
    {
        var db = GetDbContext();
        // Serialize updates before loading the current associations.
        var product = await db.Products
            .FromSql($"SELECT * FROM products WHERE id = {checked((long)id)} AND deleted_at IS NULL FOR UPDATE")
            .FirstOrDefaultAsync(cancellationToken);
        if (product != null && includeIndustries)
            await db.Entry(product).Collection(p => p.ProductIndustries).LoadAsync(cancellationToken);
        return product;
    }

    public Task<int> CountIndustriesAsync(ulong[] ids, CancellationToken cancellationToken) =>
        GetDbContext().Industries.CountAsync(i => ids.Contains(i.Id), cancellationToken);

    public Task<List<IndustryLookupResponse>> GetIndustryLookupsAsync(CancellationToken cancellationToken) =>
        GetDbContext().Industries.AsNoTracking()
            .OrderBy(i => i.Name).ThenBy(i => i.Id)
            .Select(i => new IndustryLookupResponse(i.Id, i.Code, i.Name, i.IsActive))
            .ToListAsync(cancellationToken);

    public Task<List<ProductPartnerOption>> GetPartnerLookupsAsync(CancellationToken cancellationToken) =>
        GetDbContext().Partners.AsNoTracking()
            .OrderBy(p => p.Name).ThenBy(p => p.Id)
            .Select(p => new ProductPartnerOption(p.Id, p.Code, p.Name, p.PartnerType, p.Status))
            .ToListAsync(cancellationToken);

    public void RemoveIndustryLinks(IEnumerable<ProductIndustry> links) =>
        GetDbContext().ProductIndustries.RemoveRange(links);

    public void MarkUpdated(Product product) =>
        GetDbContext().Entry(product).Property(p => p.LastModifiedAt).IsModified = true;

    public async Task<bool> CodeExistsAsync(
        string code, CancellationToken cancellationToken = default)
    {
        // The unique index also reserves codes belonging to soft-deleted products.
        using var scope = GetDbContext().DisableSoftDelete();
        return await AnyAsync(x => x.Code == code, cancellationToken);
    }

    public async Task<ProductAnalyticsResponse> GetProductAnalyticsAsync(
        GetProductAnalyticsQuery query,
        CancellationToken cancellationToken)
    {
        var db = GetDbContext();
        var period = ResolveAnalyticsPeriod(query);

        var predicate = SearchNormalizer.BuildVietnameseTextSearchPredicate<Product>(
            query.Search, x => x.Code, x => x.Name, x => x.Description)
            .AndAlso(x =>
                (string.IsNullOrEmpty(query.Status) || x.Status == query.Status) &&
                (string.IsNullOrEmpty(query.PricingModel) || x.PricingModel == query.PricingModel) &&
                (!query.IndustryId.HasValue || x.ProductIndustries.Any(link => link.IndustryId == query.IndustryId.Value && link.Industry.DeletedAt == null)) &&
                (!query.OwnerUserId.HasValue || x.OwnerUserId == query.OwnerUserId.Value));

        var products = await db.Products
            .AsNoTracking()
            .AsSplitQuery()
            .Where(predicate)
            .Include(p => p.OwnerUser)
            .Include(p => p.ProductIndustries)
                .ThenInclude(pi => pi.Industry)
            .Include(p => p.ProductPartners)
                .ThenInclude(pp => pp.Partner)
            .Include(p => p.ProjectProducts)
                .ThenInclude(pp => pp.Project)
                    .ThenInclude(proj => proj.Contract).ThenInclude(c => c!.ValueReports)
            .Include(p => p.SaasSubscriptions.Where(s => s.ProjectId != null))
                .ThenInclude(s => s.Project)
                    .ThenInclude(proj => proj!.Contract).ThenInclude(c => c!.ValueReports)
            .OrderBy(p => p.Id)
            .ToListAsync(cancellationToken);

        var distinctPeriodProjectIds = new HashSet<ulong>();
        var linkedProjects = new Dictionary<ulong, Project>();

        var productItems = new List<ProductChartItemDto>(products.Count);
        foreach (var prod in products)
        {
            var validProjects = prod.ProjectProducts
                .Select(pp => (Project?)pp.Project)
                .Concat(prod.SaasSubscriptions.Select(s => s.Project))
                .OfType<Project>()
                .Where(proj => proj.DeletedAt == null)
                .DistinctBy(proj => proj.Id)
                .ToList();

            foreach (var project in validProjects)
                linkedProjects.TryAdd(project.Id, project);

            var periodProjects = validProjects
                .Where(proj => proj.StartDate == null || proj.StartDate >= period.FromDate && proj.StartDate <= period.ToDate)
                .ToList();

            foreach (var proj in periodProjects)
                distinctPeriodProjectIds.Add(proj.Id);

            var compareProjects = validProjects
                .Where(proj => proj.StartDate == null || proj.StartDate >= period.CompareFromDate && proj.StartDate <= period.CompareToDate)
                .ToList();

            decimal? prodPeriodRevenue = ContractTotal(periodProjects, period.ToDate);
            decimal? prodCompareRevenue = ContractTotal(compareProjects, period.CompareToDate);
            decimal? prodAllTimeRevenue = ContractTotal(validProjects, DateOnly.FromDateTime(DateTime.UtcNow.AddHours(7)));

            var industries = prod.ProductIndustries
                .Where(pi => pi.Industry != null && pi.Industry.DeletedAt == null)
                .OrderBy(pi => pi.IndustryId)
                .Select(pi => new ProductIndustryResponse(pi.IndustryId, pi.Industry.Code, pi.Industry.Name))
                .ToList();

            var partners = prod.ProductPartners
                .Where(pp => pp.Partner != null && pp.Partner.DeletedAt == null)
                .OrderBy(pp => pp.PartnerId).ThenBy(pp => pp.RelationType)
                .Select(pp => new ProductPartnerResponse(
                    pp.PartnerId, pp.Partner.Code, pp.Partner.Name, pp.RelationType, pp.Notes))
                .ToList();

            string? ownerName = null;
            if (prod.OwnerUser != null)
            {
                var fullName = ((prod.OwnerUser.LastName ?? "") + " " + (prod.OwnerUser.FirstName ?? "")).Trim();
                ownerName = fullName.Length > 0 ? fullName : prod.OwnerUser.UserName ?? prod.OwnerUser.Email;
            }

            productItems.Add(new ProductChartItemDto
            {
                Id = prod.Id,
                Code = prod.Code,
                Name = prod.Name,
                Description = prod.Description,
                Status = prod.Status,
                PricingModel = prod.PricingModel,
                DemoUrl = prod.DemoUrl,
                OwnerUserId = prod.OwnerUserId,
                OwnerName = ownerName,
                CreatedAt = prod.CreatedAt,
                LastModifiedAt = prod.LastModifiedAt,
                Industries = industries,
                PartnerCount = partners.Select(p => p.PartnerId).Distinct().Count(),
                Partners = partners,
                TotalLinkedProjects = validProjects.Count,
                PeriodLinkedProjects = periodProjects.Count,
                ContractCurrency = validProjects.Select(p => p.Currency).Distinct().Count() > 1 ? "MULTI" : validProjects.FirstOrDefault()?.Currency ?? "VND",
                ContractRevenue = prodPeriodRevenue,
                TotalContractRevenueAllTime = prodAllTimeRevenue,
                RevenueGrowthPercent = ContractGrowth(prodPeriodRevenue, prodCompareRevenue)
            });
        }

        var linked = linkedProjects.Values;
        var totalPeriodRevenue = ContractTotal(linked.Where(p => p.StartDate == null || p.StartDate >= period.FromDate && p.StartDate <= period.ToDate), period.ToDate);
        var totalCompareRevenue = ContractTotal(linked.Where(p => p.StartDate == null || p.StartDate >= period.CompareFromDate && p.StartDate <= period.CompareToDate), period.CompareToDate);
        var summary = new ProductAnalyticsSummaryDto(
            TotalProducts: productItems.Count,
            ActiveProducts: productItems.Count(p => p.Status == "ACTIVE"),
            ProductsWithProjects: productItems.Count(p => p.TotalLinkedProjects > 0),
            TotalLinkedProjects: distinctPeriodProjectIds.Count,
            TotalContractRevenue: totalPeriodRevenue,
            RevenueGrowthPercent: ContractGrowth(totalPeriodRevenue, totalCompareRevenue));

        // Status breakdown
        var statusBreakdown = productItems
            .GroupBy(p => p.Status)
            .OrderByDescending(g => g.Count())
            .ThenBy(g => g.Key)
            .Select(g => new ProductStatusChartDto(
                g.Key,
                g.Count()))
            .ToList();

        // Industry breakdown
        var industryBreakdown = BuildIndustryBreakdown(productItems);

        return new ProductAnalyticsResponse(
            PeriodInfo: period,
            Summary: summary,
            Products: productItems,
            StatusBreakdown: statusBreakdown,
            IndustryBreakdown: industryBreakdown);
    }

    private static List<ProductIndustryChartDto> BuildIndustryBreakdown(List<ProductChartItemDto> products)
    {
        var result = products
            .Where(p => p.Industries.Count > 0)
            .SelectMany(p => p.Industries.Select(ind => (Industry: ind, Product: p)))
            .GroupBy(x => (x.Industry.Id, x.Industry.Code, x.Industry.Name))
            .Select(g => new ProductIndustryChartDto(
                g.Key.Id,
                g.Key.Code,
                g.Key.Name,
                g.Count(),
                g.Select(x => x.Product.ContractCurrency).Distinct().Count() > 1 ? null : ProjectFinancials.SumComplete(g.Select(x => x.Product.ContractRevenue))))
            .OrderByDescending(x => x.ProductCount)
            .ThenBy(x => x.IndustryName)
            .ToList();

        var unassigned = products.Where(p => p.Industries.Count == 0).ToList();
        if (unassigned.Count > 0)
        {
            result.Add(new ProductIndustryChartDto(
                null,
                "UNASSIGNED",
                "Chưa phân loại",
                unassigned.Count,
                unassigned.Select(x => x.ContractCurrency).Distinct().Count() > 1 ? null : ProjectFinancials.SumComplete(unassigned.Select(x => x.ContractRevenue))));
        }

        return result;
    }

    private static ProductAnalyticsPeriodDto ResolveAnalyticsPeriod(GetProductAnalyticsQuery filter)
    {
        var now = DateTime.UtcNow.AddHours(7);
        var today = DateOnly.FromDateTime(now);

        var effectivePeriodType = filter.PeriodType ?? (
            filter.FromDate.HasValue || filter.ToDate.HasValue ? DashboardPeriodType.Custom :
            filter.SpecificDay.HasValue ? DashboardPeriodType.Day :
            filter.Month.HasValue ? DashboardPeriodType.Month :
            filter.Quarter.HasValue ? DashboardPeriodType.Quarter :
            filter.Year.HasValue ? DashboardPeriodType.Year :
            DashboardPeriodType.Quarter // Default to current quarter like BOD Executive Dashboard
        );

        DateOnly fromDate;
        DateOnly toDate;
        DateOnly compareFromDate;
        DateOnly compareToDate;
        string displayText;

        switch (effectivePeriodType)
        {
            case DashboardPeriodType.Day:
                {
                    var day = filter.SpecificDay ?? filter.FromDate ?? today;
                    fromDate = day;
                    toDate = day;
                    compareFromDate = day.AddDays(-1);
                    compareToDate = day.AddDays(-1);
                    displayText = day.ToString("dd/MM/yyyy");
                    break;
                }
            case DashboardPeriodType.Month:
                {
                    int year = Math.Clamp(filter.Year ?? now.Year, 2000, 2100);
                    int month = Math.Clamp(filter.Month ?? now.Month, 1, 12);
                    fromDate = new DateOnly(year, month, 1);
                    toDate = new DateOnly(year, month, DateTime.DaysInMonth(year, month));
                    compareFromDate = new DateOnly(year - 1, month, 1);
                    compareToDate = new DateOnly(year - 1, month, DateTime.DaysInMonth(year - 1, month));
                    displayText = $"Tháng {month:D2}/{year}";
                    break;
                }
            case DashboardPeriodType.Year:
                {
                    int year = Math.Clamp(filter.Year ?? now.Year, 2000, 2100);
                    fromDate = new DateOnly(year, 1, 1);
                    toDate = new DateOnly(year, 12, 31);
                    compareFromDate = fromDate.AddYears(-1);
                    compareToDate = toDate.AddYears(-1);
                    displayText = $"Năm {year}";
                    break;
                }
            case DashboardPeriodType.Custom:
                {
                    toDate = filter.ToDate ?? today;
                    fromDate = filter.FromDate ?? toDate.AddDays(-29);
                    if (fromDate > toDate)
                        (fromDate, toDate) = (toDate, fromDate);

                    int daysSpan = toDate.DayNumber - fromDate.DayNumber + 1;
                    compareFromDate = fromDate.AddDays(-daysSpan);
                    compareToDate = toDate.AddDays(-daysSpan);
                    displayText = $"{fromDate:dd/MM/yyyy} - {toDate:dd/MM/yyyy}";
                    break;
                }
            case DashboardPeriodType.Quarter:
            default:
                {
                    int year = Math.Clamp(filter.Year ?? now.Year, 2000, 2100);
                    int quarter = Math.Clamp(filter.Quarter ?? ((now.Month - 1) / 3 + 1), 1, 4);
                    int startMonth = (quarter - 1) * 3 + 1;
                    int endMonth = startMonth + 2;
                    fromDate = new DateOnly(year, startMonth, 1);
                    toDate = new DateOnly(year, endMonth, DateTime.DaysInMonth(year, endMonth));
                    compareFromDate = fromDate.AddYears(-1);
                    compareToDate = toDate.AddYears(-1);
                    displayText = $"Quý {quarter}/{year}";
                    break;
                }
        }

        return new ProductAnalyticsPeriodDto(
            effectivePeriodType.ToString(),
            fromDate,
            toDate,
            compareFromDate,
            compareToDate,
            displayText);
    }

    private static decimal? ContractTotal(IEnumerable<Project> source, DateOnly date)
    {
        var today = DateOnly.FromDateTime(DateTime.UtcNow.AddHours(7)); if (date > today) date = today;
        var rows = source.DistinctBy(p => p.Id).ToList();
        if (rows.Count == 0) return 0;
        if (rows.Select(p => p.Currency).Distinct().Count() > 1) return null;
        return ProjectFinancials.SumComplete(rows.Select(p => p.Contract == null ? null : ProjectContractTerms.Resolve(p.Contract, date).ContractValue));
    }
    private static decimal? ContractGrowth(decimal? current, decimal? compare) => compare > 0 ? (current - compare) / compare * 100 : null;
}
