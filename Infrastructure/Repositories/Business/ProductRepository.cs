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
            .Include(p => p.AiModels)
            .OrderBy(p => p.Id)
            .ToListAsync(cancellationToken);

        var allModels = products
            .SelectMany(p => p.AiModels.Where(m => m.DeletedAt == null))
            .ToList();

        var modelIds = allModels.Select(m => m.Id).ToArray();
        var modelById = allModels.ToDictionary(m => m.Id);
        var productById = products.ToDictionary(p => p.Id);

        var dailyUsages = modelIds.Length == 0
            ? []
            : await db.ProductAiUsages.AsNoTracking()
                .Where(u => modelIds.Contains(u.ProductAiModelId) &&
                            u.UsageDate >= period.FromDate &&
                            u.UsageDate <= period.ToDate)
                .GroupBy(u => new { u.ProductAiModelId, u.UsageDate, u.Currency })
                .Select(g => new DailyModelUsageRow(
                    g.Key.ProductAiModelId,
                    g.Key.UsageDate,
                    g.Key.Currency,
                    g.Sum(x => (long)x.RequestCount),
                    g.Sum(x => (long)x.ErrorCount),
                    g.Sum(x => x.InputTokens),
                    g.Sum(x => x.CachedInputTokens),
                    g.Sum(x => x.OutputTokens),
                    g.Sum(x => x.Cost)))
                .ToListAsync(cancellationToken);

        var compareUsages = modelIds.Length == 0
            ? []
            : await db.ProductAiUsages.AsNoTracking()
                .Where(u => modelIds.Contains(u.ProductAiModelId) &&
                            u.UsageDate >= period.CompareFromDate &&
                            u.UsageDate <= period.CompareToDate)
                .GroupBy(u => new { u.ProductAiModelId, u.Currency })
                .Select(g => new CompareModelUsageRow(
                    g.Key.ProductAiModelId,
                    g.Key.Currency,
                    g.Sum(x => x.InputTokens + x.CachedInputTokens + x.OutputTokens),
                    g.Sum(x => x.Cost)))
                .ToListAsync(cancellationToken);

        var taskUsages = modelIds.Length == 0
            ? []
            : await db.ProductAiUsages.AsNoTracking()
                .Where(u => modelIds.Contains(u.ProductAiModelId) &&
                            u.UsageDate >= period.FromDate &&
                            u.UsageDate <= period.ToDate)
                .GroupBy(u => new { u.ProductAiModelId, u.TaskName, u.Currency })
                .Select(g => new TaskModelUsageRow(
                    g.Key.ProductAiModelId,
                    g.Key.TaskName,
                    g.Key.Currency,
                    g.Sum(x => (long)x.RequestCount),
                    g.Sum(x => (long)x.ErrorCount),
                    g.Sum(x => x.InputTokens + x.CachedInputTokens + x.OutputTokens),
                    g.Sum(x => x.Cost)))
                .ToListAsync(cancellationToken);

        var dailyByModel = dailyUsages
            .GroupBy(u => u.ProductAiModelId)
            .ToDictionary(g => g.Key, g => g.ToList());

        long grandTotalTokens = dailyUsages.Sum(u => u.InputTokens + u.CachedInputTokens + u.OutputTokens);
        long compareTotalTokens = compareUsages.Sum(u => u.TotalTokens);

        decimal? totalPeriodRevenue = 0m;
        decimal? totalCompareRevenue = 0m;
        var distinctPeriodProjectIds = new HashSet<ulong>();

        var productItems = new List<ProductChartItemDto>(products.Count);
        foreach (var prod in products)
        {
            var validProjects = prod.ProjectProducts
                .Select(pp => pp.Project)
                .Where(proj => proj != null && proj.DeletedAt == null)
                .GroupBy(proj => proj.Id)
                .Select(g => g.First())
                .ToList();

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



            var prodModels = prod.AiModels.Where(m => m.DeletedAt == null).ToList();
            var prodUsages = prodModels
                .SelectMany(m => dailyByModel.GetValueOrDefault(m.Id) ?? [])
                .ToList();

            long prodRequests = prodUsages.Sum(u => u.RequestCount);
            long prodErrors = prodUsages.Sum(u => u.ErrorCount);
            long prodIn = prodUsages.Sum(u => u.InputTokens);
            long prodCached = prodUsages.Sum(u => u.CachedInputTokens);
            long prodOut = prodUsages.Sum(u => u.OutputTokens);
            long prodTotalTokens = prodIn + prodCached + prodOut;

            var prodCostsByCurrency = prodUsages
                .GroupBy(u => u.Currency)
                .OrderBy(g => g.Key)
                .Select(g => new CurrencyAmountDto(g.Key, g.Sum(x => x.Cost)))
                .ToList();

            decimal prodCostUsd = prodCostsByCurrency.FirstOrDefault(c => c.Currency == "USD")?.Amount ?? 0m;
            decimal prodCostVnd = prodCostsByCurrency.FirstOrDefault(c => c.Currency == "VND")?.Amount ?? 0m;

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
                RevenueGrowthPercent = ContractGrowth(prodPeriodRevenue, prodCompareRevenue),
                AiModelCount = prodModels.Count,
                ActiveAiModelCount = prodModels.Count(m => m.Status == "ACTIVE"),
                AiProviders = prodModels.Select(m => m.Provider).Distinct(StringComparer.OrdinalIgnoreCase).OrderBy(x => x).ToList(),
                AiRequests = prodRequests,
                AiErrors = prodErrors,
                AiSuccessRatePercent = CalculateSuccessRate(prodRequests, prodErrors),
                InputTokens = prodIn,
                CachedInputTokens = prodCached,
                OutputTokens = prodOut,
                TotalTokens = prodTotalTokens,
                TokenSharePercent = grandTotalTokens > 0
                    ? Math.Round((decimal)prodTotalTokens / grandTotalTokens * 100m, 1)
                    : 0m,
                AiCostUsd = prodCostUsd,
                AiCostVnd = prodCostVnd,
                AiCostsByCurrency = prodCostsByCurrency
            });
        }

        // Summary KPIs
        long totalAiRequests = dailyUsages.Sum(u => u.RequestCount);
        long totalAiErrors = dailyUsages.Sum(u => u.ErrorCount);
        long totalInputTokens = dailyUsages.Sum(u => u.InputTokens);
        long totalCachedTokens = dailyUsages.Sum(u => u.CachedInputTokens);
        long totalOutputTokens = dailyUsages.Sum(u => u.OutputTokens);

        var currentCostMap = dailyUsages
            .GroupBy(u => u.Currency)
            .ToDictionary(g => g.Key, g => g.Sum(x => x.Cost));
        var compareCostMap = compareUsages
            .GroupBy(u => u.Currency)
            .ToDictionary(g => g.Key, g => g.Sum(x => x.Cost));
        var allCurrencies = currentCostMap.Keys.Union(compareCostMap.Keys).OrderBy(c => c).ToList();

        var aiCostsComparison = allCurrencies
            .Select(currency =>
            {
                var cur = currentCostMap.GetValueOrDefault(currency, 0m);
                var cmp = compareCostMap.GetValueOrDefault(currency, 0m);
                return new CurrencyComparisonDto(currency, cur, cmp, CalculateGrowthPercent(cur, cmp));
            })
            .ToList();

        var linked = products.SelectMany(x => x.ProjectProducts).Select(x => x.Project).Where(p => p != null && p.DeletedAt == null).DistinctBy(p => p.Id).ToList();
        totalPeriodRevenue = ContractTotal(linked.Where(p => p.StartDate == null || p.StartDate >= period.FromDate && p.StartDate <= period.ToDate), period.ToDate);
        totalCompareRevenue = ContractTotal(linked.Where(p => p.StartDate == null || p.StartDate >= period.CompareFromDate && p.StartDate <= period.CompareToDate), period.CompareToDate);
        var summary = new ProductAnalyticsSummaryDto(
            TotalProducts: productItems.Count,
            ActiveProducts: productItems.Count(p => p.Status == "ACTIVE"),
            AiEnabledProducts: productItems.Count(p => p.AiModelCount > 0),
            ProductsWithProjects: productItems.Count(p => p.TotalLinkedProjects > 0),
            TotalLinkedProjects: distinctPeriodProjectIds.Count,
            TotalContractRevenue: totalPeriodRevenue,
            RevenueGrowthPercent: ContractGrowth(totalPeriodRevenue, totalCompareRevenue),
            TotalAiModels: allModels.Count,
            ActiveAiModels: allModels.Count(m => m.Status == "ACTIVE"),
            TotalAiRequests: totalAiRequests,
            TotalAiErrors: totalAiErrors,
            AiSuccessRatePercent: CalculateSuccessRate(totalAiRequests, totalAiErrors),
            TotalInputTokens: totalInputTokens,
            TotalCachedInputTokens: totalCachedTokens,
            TotalOutputTokens: totalOutputTokens,
            TotalAiTokens: grandTotalTokens,
            TokenGrowthPercent: CalculateGrowthPercent(grandTotalTokens, compareTotalTokens),
            TotalAiCostUsd: currentCostMap.GetValueOrDefault("USD", 0m),
            TotalAiCostVnd: currentCostMap.GetValueOrDefault("VND", 0m),
            AiCostsByCurrency: aiCostsComparison);

        // Trend buckets (daily when <= 45 days, monthly otherwise)
        var trendBuckets = BuildProductAiTrend(period, productItems, modelById, dailyUsages);

        // Status breakdown
        var statusBreakdown = productItems
            .GroupBy(p => p.Status)
            .OrderByDescending(g => g.Count())
            .ThenBy(g => g.Key)
            .Select(g => new ProductStatusChartDto(
                g.Key,
                g.Count(),
                g.Count(p => p.AiModelCount > 0),
                g.Sum(p => p.TotalTokens)))
            .ToList();

        // Industry breakdown
        var industryBreakdown = BuildIndustryBreakdown(productItems);

        // Provider + Model breakdown
        var aiModelBreakdown = allModels
            .GroupBy(m => (Provider: m.Provider, ModelName: m.ModelName))
            .Select(g =>
            {
                var usages = g.SelectMany(m => dailyByModel.GetValueOrDefault(m.Id) ?? []).ToList();
                var reqs = usages.Sum(u => u.RequestCount);
                var inTok = usages.Sum(u => u.InputTokens);
                var cacheTok = usages.Sum(u => u.CachedInputTokens);
                var outTok = usages.Sum(u => u.OutputTokens);
                var totTok = inTok + cacheTok + outTok;
                var costs = usages
                    .GroupBy(u => u.Currency)
                    .OrderBy(c => c.Key)
                    .Select(c => new CurrencyAmountDto(c.Key, c.Sum(x => x.Cost)))
                    .ToList();
                var linkedProdNames = g
                    .Select(m => productById[m.ProductId].Name)
                    .Distinct()
                    .OrderBy(n => n)
                    .ToList();

                return new ProductAiProviderModelChartDto(
                    g.Key.Provider,
                    g.Key.ModelName,
                    linkedProdNames.Count,
                    linkedProdNames,
                    reqs,
                    inTok,
                    cacheTok,
                    outTok,
                    totTok,
                    grandTotalTokens > 0 ? Math.Round((decimal)totTok / grandTotalTokens * 100m, 1) : 0m,
                    costs.FirstOrDefault(c => c.Currency == "USD")?.Amount ?? 0m,
                    costs.FirstOrDefault(c => c.Currency == "VND")?.Amount ?? 0m,
                    costs);
            })
            .OrderByDescending(x => x.TotalTokens)
            .ThenByDescending(x => x.ProductCount)
            .ThenBy(x => x.Provider)
            .ThenBy(x => x.ModelName)
            .ToList();

        // Top 10 AI tasks across products
        var topAiTasks = taskUsages
            .OrderByDescending(t => t.TotalTokens)
            .ThenByDescending(t => t.Cost)
            .Take(10)
            .Select(t =>
            {
                var model = modelById[t.ProductAiModelId];
                var prod = productById[model.ProductId];
                return new ProductTopAiTaskChartDto(
                    prod.Id,
                    prod.Code,
                    prod.Name,
                    model.Id,
                    model.Name,
                    model.Provider,
                    model.ModelName,
                    t.TaskName,
                    t.RequestCount,
                    t.ErrorCount,
                    t.TotalTokens,
                    t.Cost,
                    t.Currency);
            })
            .ToList();

        return new ProductAnalyticsResponse(
            PeriodInfo: period,
            Summary: summary,
            Products: productItems,
            ProductAiTrend: trendBuckets,
            StatusBreakdown: statusBreakdown,
            IndustryBreakdown: industryBreakdown,
            AiModelBreakdown: aiModelBreakdown,
            TopAiTasks: topAiTasks);
    }

    private static List<ProductAiTrendBucketDto> BuildProductAiTrend(
        ProductAnalyticsPeriodDto period,
        List<ProductChartItemDto> products,
        Dictionary<ulong, ProductAiModel> modelById,
        List<DailyModelUsageRow> dailyUsages)
    {
        var buckets = new List<(string Label, DateOnly Start, DateOnly End)>();
        int totalDays = period.ToDate.DayNumber - period.FromDate.DayNumber + 1;

        if (totalDays <= 45)
        {
            for (var d = period.FromDate; d <= period.ToDate; d = d.AddDays(1))
            {
                buckets.Add((d.ToString("dd/MM"), d, d));
            }
        }
        else
        {
            var cur = new DateOnly(period.FromDate.Year, period.FromDate.Month, 1);
            var endMonth = new DateOnly(period.ToDate.Year, period.ToDate.Month, 1);
            bool multiYear = period.FromDate.Year != period.ToDate.Year;

            while (cur <= endMonth)
            {
                var start = cur < period.FromDate ? period.FromDate : cur;
                var lastDay = new DateOnly(cur.Year, cur.Month, DateTime.DaysInMonth(cur.Year, cur.Month));
                var end = lastDay > period.ToDate ? period.ToDate : lastDay;
                var label = multiYear ? $"T{cur.Month}/{cur.Year % 100:D2}" : $"T{cur.Month}";
                buckets.Add((label, start, end));
                cur = cur.AddMonths(1);
            }
        }

        var productMeta = products.ToDictionary(p => p.Id, p => (p.Code, p.Name));
        var result = new List<ProductAiTrendBucketDto>(buckets.Count);

        foreach (var (label, start, end) in buckets)
        {
            var slice = dailyUsages
                .Where(u => u.UsageDate >= start && u.UsageDate <= end)
                .ToList();

            var byProduct = slice
                .GroupBy(u => modelById[u.ProductAiModelId].ProductId)
                .Select(g =>
                {
                    var (code, name) = productMeta[g.Key];
                    return new ProductAiTrendSeriesItemDto(
                        g.Key,
                        code,
                        name,
                        g.Sum(x => x.RequestCount),
                        g.Sum(x => x.InputTokens + x.CachedInputTokens + x.OutputTokens),
                        g.Where(x => x.Currency == "USD").Sum(x => x.Cost),
                        g.Where(x => x.Currency == "VND").Sum(x => x.Cost));
                })
                .OrderByDescending(x => x.TotalTokens)
                .ThenBy(x => x.ProductId)
                .ToList();

            var inTok = slice.Sum(x => x.InputTokens);
            var cacheTok = slice.Sum(x => x.CachedInputTokens);
            var outTok = slice.Sum(x => x.OutputTokens);

            result.Add(new ProductAiTrendBucketDto(
                Label: label,
                FromDate: start,
                ToDate: end,
                TotalRequests: slice.Sum(x => x.RequestCount),
                TotalInputTokens: inTok,
                TotalCachedInputTokens: cacheTok,
                TotalOutputTokens: outTok,
                TotalTokens: inTok + cacheTok + outTok,
                TotalCostUsd: slice.Where(x => x.Currency == "USD").Sum(x => x.Cost),
                TotalCostVnd: slice.Where(x => x.Currency == "VND").Sum(x => x.Cost),
                ByProduct: byProduct));
        }

        return result;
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
                g.Count(x => x.Product.AiModelCount > 0),
                g.Select(x => x.Product.ContractCurrency).Distinct().Count() > 1 ? null : ProjectFinancials.SumComplete(g.Select(x => x.Product.ContractRevenue)),
                g.Sum(x => x.Product.TotalTokens),
                g.Sum(x => x.Product.AiCostUsd),
                g.Sum(x => x.Product.AiCostVnd)))
            .OrderByDescending(x => x.ProductCount)
            .ThenByDescending(x => x.TotalAiTokens)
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
                unassigned.Count(p => p.AiModelCount > 0),
                unassigned.Select(x => x.ContractCurrency).Distinct().Count() > 1 ? null : ProjectFinancials.SumComplete(unassigned.Select(x => x.ContractRevenue)),
                unassigned.Sum(p => p.TotalTokens),
                unassigned.Sum(p => p.AiCostUsd),
                unassigned.Sum(p => p.AiCostVnd)));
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

    private static decimal CalculateGrowthPercent(decimal current, decimal compare) =>
        compare > 0m ? Math.Round((current - compare) / compare * 100m, 1) : 0m;

    private static decimal? CalculateSuccessRate(long requests, long errors) =>
        requests > 0 ? Math.Round(Math.Max(0m, (decimal)(requests - errors) / requests * 100m), 1) : null;

    private sealed record DailyModelUsageRow(
        ulong ProductAiModelId,
        DateOnly UsageDate,
        string Currency,
        long RequestCount,
        long ErrorCount,
        long InputTokens,
        long CachedInputTokens,
        long OutputTokens,
        decimal Cost);

    private sealed record CompareModelUsageRow(
        ulong ProductAiModelId,
        string Currency,
        long TotalTokens,
        decimal Cost);

    private sealed record TaskModelUsageRow(
        ulong ProductAiModelId,
        string TaskName,
        string Currency,
        long RequestCount,
        long ErrorCount,
        long TotalTokens,
        decimal Cost);
}
