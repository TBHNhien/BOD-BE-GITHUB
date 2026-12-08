using Application.Handlers.SaasPortfolio.DTOs;
using Application.Handlers.SaasPortfolio.Queries.GetSaasPortfolio;
using Application.Handlers.SaasPortfolio.Queries.GetSaasProductOverview;
using Application.Interfaces.Services;
using Domain.Entities.Business;
using Domain.Enums;
using Infrastructure.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;

namespace Infrastructure.Services;

public class SaasPortfolioService(
    MebiCoreDbContext context,
    IDateTimeService dateTimeService) : ISaasPortfolioService
{
    private const int RenewalWindowDays = 90;

    public async Task<SaasPortfolioResponse> GetPortfolioAsync(
        GetSaasPortfolioQuery query,
        CancellationToken cancellationToken = default)
    {
        var period = ResolvePeriod(query.PeriodType!.Value, query.Year!.Value, query.Month, query.AsOfDate);
        var prevPeriod = ResolvePreviousYearPeriod(period);
        var currencyMatches = string.IsNullOrWhiteSpace(query.Currency) ||
                              string.Equals(query.Currency.Trim(), "VND", StringComparison.OrdinalIgnoreCase);

        var products = await context.Products
            .AsNoTracking()
            .AsSplitQuery()
            .Include(p => p.ProductIndustries)
                .ThenInclude(pi => pi.Industry)
            .OrderBy(p => p.Name)
            .ThenBy(p => p.Id)
            .ToListAsync(cancellationToken);

        var subscriptions = currencyMatches
            ? await LoadSubscriptionsAsync(cancellationToken)
            : [];

        // 1. Portfolio-level monthly trend (12 points T1..T12 of selected year)
        var monthlyTrend = new List<SaasMonthlyTrendPointDto>(12);
        decimal? yearTotalRevenue = null;
        decimal? prevYearTotalRevenue = null;

        for (var m = 1; m <= 12; m++)
        {
            var curRev = ComputePortfolioMonthRevenue(subscriptions, period.Year, m, period.CutoffDate);
            var prevRev = ComputePortfolioMonthRevenue(subscriptions, prevPeriod.Year, m, prevPeriod.CutoffDate);

            monthlyTrend.Add(new SaasMonthlyTrendPointDto
            {
                Label = $"T{m}/{period.Year}",
                Year = period.Year,
                Month = m,
                Revenue = curRev,
                GrowthPercent = curRev.HasValue ? PercentChange(curRev, prevRev) : null
            });

            if (curRev.HasValue)
                yearTotalRevenue = (yearTotalRevenue ?? 0m) + curRev.Value;
            if (prevRev.HasValue)
                prevYearTotalRevenue = (prevYearTotalRevenue ?? 0m) + prevRev.Value;
        }

        // 2. Portfolio summary KPIs
        var totalRevenue = period.PeriodType == DashboardPeriodType.Month
            ? monthlyTrend[period.Month!.Value - 1].Revenue
            : yearTotalRevenue;
        var prevTotalRevenue = period.PeriodType == DashboardPeriodType.Month
            ? ComputePortfolioMonthRevenue(subscriptions, prevPeriod.Year, prevPeriod.Month!.Value, prevPeriod.CutoffDate)
            : prevYearTotalRevenue;

        var activeAtCutoff = subscriptions.Where(s => IsActiveAt(s, period.CutoffDate)).ToList();
        var prevActiveAtCutoff = subscriptions.Where(s => IsActiveAt(s, prevPeriod.CutoffDate)).ToList();

        var totalMrr = SumNullable(activeAtCutoff.Select(s => s.Mrr));
        var prevTotalMrr = SumNullable(prevActiveAtCutoff.Select(s => s.Mrr));
        var totalArr = totalMrr.HasValue ? totalMrr.Value * 12m : (decimal?)null;
        var prevTotalArr = prevTotalMrr.HasValue ? prevTotalMrr.Value * 12m : (decimal?)null;

        var customerStatus = ComputeCustomerStatus(subscriptions, period.From, period.CutoffDate);
        var prevCustomerStatus = ComputeCustomerStatus(subscriptions, prevPeriod.From, prevPeriod.CutoffDate);

        // 3. Per-product breakdown (supporting both single-product and combo allocations)
        var productCards = new List<SaasPortfolioProductDto>(products.Count);
        foreach (var product in products)
        {
            var monthlyRevenues = new List<decimal?>(12);
            decimal? prodYearRevenue = null;
            decimal? prodPrevYearRevenue = null;

            for (var m = 1; m <= 12; m++)
            {
                var curRev = ComputeProductMonthRevenue(subscriptions, product.Id, period.Year, m, period.CutoffDate);
                var prevRev = ComputeProductMonthRevenue(subscriptions, product.Id, prevPeriod.Year, m, prevPeriod.CutoffDate);
                monthlyRevenues.Add(curRev);

                if (curRev.HasValue)
                    prodYearRevenue = (prodYearRevenue ?? 0m) + curRev.Value;
                if (prevRev.HasValue)
                    prodPrevYearRevenue = (prodPrevYearRevenue ?? 0m) + prevRev.Value;
            }

            var prodRevenue = period.PeriodType == DashboardPeriodType.Month
                ? monthlyRevenues[period.Month!.Value - 1]
                : prodYearRevenue;
            var prodPrevRevenue = period.PeriodType == DashboardPeriodType.Month
                ? ComputeProductMonthRevenue(subscriptions, product.Id, prevPeriod.Year, prevPeriod.Month!.Value, prevPeriod.CutoffDate)
                : prodPrevYearRevenue;

            var prodActiveAllocations = GetProductAllocationsAt(subscriptions, product.Id, period.CutoffDate);
            var prodPrevActiveAllocations = GetProductAllocationsAt(subscriptions, product.Id, prevPeriod.CutoffDate);

            var prodMrr = SumNullable(prodActiveAllocations.Select(x => x.AllocatedMrr));
            var prodPrevMrr = SumNullable(prodPrevActiveAllocations.Select(x => x.AllocatedMrr));
            var prodArr = prodMrr.HasValue ? prodMrr.Value * 12m : (decimal?)null;
            var prodPrevArr = prodPrevMrr.HasValue ? prodPrevMrr.Value * 12m : (decimal?)null;

            var prodCustomers = prodActiveAllocations
                .Select(x => GetCustomerKey(x.Subscription))
                .Where(k => k != null)
                .Distinct()
                .Count();
            var prodPrevCustomers = prodPrevActiveAllocations
                .Select(x => GetCustomerKey(x.Subscription))
                .Where(k => k != null)
                .Distinct()
                .Count();

            var group = product.ProductIndustries
                .Where(pi => pi.Industry != null && pi.Industry.DeletedAt == null)
                .OrderBy(pi => pi.Industry.Name)
                .Select(pi => pi.Industry.Name)
                .FirstOrDefault();

            productCards.Add(new SaasPortfolioProductDto
            {
                Id = product.Id,
                Code = product.Code,
                Name = product.Name,
                Description = product.Description,
                Group = group,
                Status = product.Status,
                PricingModel = product.PricingModel,
                Customers = prodCustomers,
                CustomerGrowthPercent = PercentChange(prodCustomers, prodPrevCustomers),
                Revenue = prodRevenue,
                RevenueGrowthPercent = PercentChange(prodRevenue, prodPrevRevenue),
                Mrr = prodMrr,
                MrrGrowthPercent = PercentChange(prodMrr, prodPrevMrr),
                Arr = prodArr,
                ArrGrowthPercent = PercentChange(prodArr, prodPrevArr),
                MonthlyRevenue = monthlyRevenues
            });
        }

        // Compute portfolio shares across products
        var sumProductRevenue = productCards.Where(p => p.Revenue > 0m).Sum(p => p.Revenue!.Value);
        var sumProductCustomers = productCards.Where(p => p.Customers > 0).Sum(p => p.Customers!.Value);
        foreach (var card in productCards)
        {
            card.RevenueSharePercent = sumProductRevenue > 0m && card.Revenue.HasValue
                ? Math.Round(card.Revenue.Value / sumProductRevenue * 100m, 1)
                : null;
            card.CustomerSharePercent = sumProductCustomers > 0 && card.Customers.HasValue
                ? Math.Round((decimal)card.Customers.Value / sumProductCustomers * 100m, 1)
                : null;
        }

        productCards = productCards
            .OrderByDescending(x => x.Revenue ?? -1m)
            .ThenByDescending(x => x.Mrr ?? -1m)
            .ThenBy(x => x.Name)
            .ToList();

        return new SaasPortfolioResponse
        {
            Year = period.Year,
            PeriodType = period.PeriodType.ToString(),
            Month = period.Month,
            From = period.From,
            To = period.To,
            CutoffDate = period.CutoffDate,
            Summary = new SaasPortfolioSummaryDto
            {
                TotalProducts = products.Count,
                TotalCustomers = customerStatus.Active,
                CustomerGrowthPercent = PercentChange(customerStatus.Active, prevCustomerStatus.Active),
                TotalRevenue = totalRevenue,
                RevenueGrowthPercent = PercentChange(totalRevenue, prevTotalRevenue),
                Mrr = totalMrr,
                MrrGrowthPercent = PercentChange(totalMrr, prevTotalMrr),
                Arr = totalArr,
                ArrGrowthPercent = PercentChange(totalArr, prevTotalArr)
            },
            MonthlyTrend = monthlyTrend,
            CustomerStatus = customerStatus,
            Products = productCards
        };
    }

    public async Task<SaasProductOverviewResponse?> GetProductOverviewAsync(
        GetSaasProductOverviewQuery query,
        CancellationToken cancellationToken = default)
    {
        var product = await context.Products
            .AsNoTracking()
            .AsSplitQuery()
            .Include(p => p.ProductIndustries)
                .ThenInclude(pi => pi.Industry)
            .Include(p => p.ProductPartners)
                .ThenInclude(pp => pp.Partner)
                    .ThenInclude(pa => pa.Industry)
            .FirstOrDefaultAsync(p => p.Id == query.ProductId, cancellationToken);

        if (product == null)
            return null;

        var period = ResolvePeriod(query.PeriodType!.Value, query.Year!.Value, query.Month, query.AsOfDate);
        var prevPeriod = ResolvePreviousYearPeriod(period);
        var currencyMatches = string.IsNullOrWhiteSpace(query.Currency) ||
                              string.Equals(query.Currency.Trim(), "VND", StringComparison.OrdinalIgnoreCase);

        var allSubscriptions = currencyMatches
            ? await LoadSubscriptionsAsync(cancellationToken)
            : [];

        var productSubscriptions = allSubscriptions
            .Where(s => TouchesProduct(s, product.Id))
            .ToList();

        var hasAnySubscription = productSubscriptions.Count > 0;

        // 1. Monthly finance (12 points T1..T12; cost/profit/cashIn/cashOut = null until real cost/cash tables exist)
        var monthlyFinance = new List<SaasMonthlyFinancePointDto>(12);
        decimal? yearRevenue = null;
        decimal? prevYearRevenue = null;

        for (var m = 1; m <= 12; m++)
        {
            var curRev = hasAnySubscription
                ? ComputeProductMonthRevenue(productSubscriptions, product.Id, period.Year, m, period.CutoffDate)
                : null;
            var prevRev = hasAnySubscription
                ? ComputeProductMonthRevenue(productSubscriptions, product.Id, prevPeriod.Year, m, prevPeriod.CutoffDate)
                : null;

            monthlyFinance.Add(new SaasMonthlyFinancePointDto
            {
                Label = $"T{m}/{period.Year}",
                Year = period.Year,
                Month = m,
                Revenue = curRev,
                Cost = null,
                Profit = null,
                CashIn = null,
                CashOut = null
            });

            if (curRev.HasValue)
                yearRevenue = (yearRevenue ?? 0m) + curRev.Value;
            if (prevRev.HasValue)
                prevYearRevenue = (prevYearRevenue ?? 0m) + prevRev.Value;
        }

        var periodRevenue = period.PeriodType == DashboardPeriodType.Month
            ? monthlyFinance[period.Month!.Value - 1].Revenue
            : yearRevenue;
        var prevPeriodRevenue = hasAnySubscription
            ? period.PeriodType == DashboardPeriodType.Month
                ? ComputeProductMonthRevenue(productSubscriptions, product.Id, prevPeriod.Year, prevPeriod.Month!.Value, prevPeriod.CutoffDate)
                : prevYearRevenue
            : null;

        // 2. Active MRR / ARR & Customer Status
        var activeAllocations = GetProductAllocationsAt(productSubscriptions, product.Id, period.CutoffDate);
        var prevActiveAllocations = GetProductAllocationsAt(productSubscriptions, product.Id, prevPeriod.CutoffDate);

        var mrr = hasAnySubscription ? SumNullable(activeAllocations.Select(x => x.AllocatedMrr)) : null;
        var prevMrr = hasAnySubscription ? SumNullable(prevActiveAllocations.Select(x => x.AllocatedMrr)) : null;
        var arr = mrr.HasValue ? mrr.Value * 12m : (decimal?)null;
        var prevArr = prevMrr.HasValue ? prevMrr.Value * 12m : (decimal?)null;

        var ytdStart = new DateOnly(period.Year, 1, 1);
        var prevYtdStart = new DateOnly(prevPeriod.Year, 1, 1);

        var customerStatus = ComputeCustomerStatus(productSubscriptions, period.From, period.CutoffDate);
        var ytdStatus = ComputeCustomerStatus(productSubscriptions, ytdStart, period.CutoffDate);
        var prevYtdStatus = ComputeCustomerStatus(productSubscriptions, prevYtdStart, prevPeriod.CutoffDate);

        // 3. Package mix (from active subscriptions of this product)
        var packageMix = BuildPackageMix(activeAllocations.Select(x => x.Subscription).ToList());

        // 4. Customer cards + Industry mix
        var partnerIds = productSubscriptions
            .Where(s => s.PartnerId.HasValue)
            .Select(s => s.PartnerId!.Value)
            .Distinct()
            .ToList();

        var projectCountsByPartner = partnerIds.Count > 0
            ? await context.Projects
                .AsNoTracking()
                .Where(p => p.CustomerPartnerId.HasValue && partnerIds.Contains(p.CustomerPartnerId.Value))
                .GroupBy(p => p.CustomerPartnerId!.Value)
                .ToDictionaryAsync(g => g.Key, g => g.Count(), cancellationToken)
            : new Dictionary<ulong, int>();

        var activeProductNamesByCustomer = BuildActiveProductNamesByCustomer(allSubscriptions, period.CutoffDate);
        var customers = BuildCustomerCards(
            productSubscriptions,
            product.Id,
            period,
            projectCountsByPartner,
            activeProductNamesByCustomer);

        var industryMix = BuildIndustryMix(
            activeAllocations.Select(x => x.Subscription).ToList(),
            product);

        // 5. Contracts summary (derived from subscriptions touching this product)
        var subsUpToCutoff = productSubscriptions.Where(s => s.StartDate <= period.CutoffDate).ToList();
        var contracts = new SaasProductContractsDto
        {
            Total = subsUpToCutoff.Count,
            Active = activeAllocations.Count,
            ActiveValue = arr ?? 0m,
            RevenueYtd = yearRevenue ?? 0m
        };

        var group = product.ProductIndustries
            .Where(pi => pi.Industry != null && pi.Industry.DeletedAt == null)
            .OrderBy(pi => pi.Industry.Name)
            .Select(pi => pi.Industry.Name)
            .FirstOrDefault();

        return new SaasProductOverviewResponse
        {
            Year = period.Year,
            PeriodType = period.PeriodType.ToString(),
            Month = period.Month,
            From = period.From,
            To = period.To,
            CutoffDate = period.CutoffDate,
            Product = new SaasProductProfileDto
            {
                Id = product.Id,
                Code = product.Code,
                Name = product.Name,
                Description = product.Description,
                Group = group,
                Status = product.Status,
                PricingModel = product.PricingModel,
                Version = null,
                VersionDate = null,
                RoadmapLabel = null
            },
            Kpi = new SaasProductKpiDto
            {
                Customers = customerStatus.Active,
                CustomerGrowthPercent = PercentChange(customerStatus.Active, prevYtdStatus.Active),
                NewCustomersYtd = ytdStatus.NewCustomers,
                NewCustomersGrowthPercent = PercentChange(ytdStatus.NewCustomers, prevYtdStatus.NewCustomers),
                RenewalDue = customerStatus.RenewalDue,
                Churned = customerStatus.Churned,
                ChurnedDeltaPercent = PercentChange(customerStatus.Churned, prevYtdStatus.Churned),
                Revenue = periodRevenue,
                RevenueGrowthPercent = PercentChange(periodRevenue, prevPeriodRevenue),
                Mrr = mrr,
                MrrGrowthPercent = PercentChange(mrr, prevMrr),
                Arr = arr,
                ArrGrowthPercent = PercentChange(arr, prevArr),
                MarginPercent = null,
                MarginDeltaPoints = null
            },
            Usage = new SaasProductUsageDto
            {
                ActiveUsers = null,
                UptimePercent = null,
                AvgLatencyMs = null,
                NpsScore = null
            },
            PackageMix = packageMix,
            IndustryMix = industryMix,
            RoadmapItems = [],
            CustomerStatus = customerStatus,
            Customers = customers,
            Pnl = new SaasProductPnlDto
            {
                Revenue = periodRevenue,
                DirectCost = null,
                Opex = null,
                Profit = null,
                MarginPercent = null,
                DirectCostPercent = null,
                OpexPercent = null
            },
            MonthlyFinance = monthlyFinance,
            Contracts = contracts,
            Documents =
            [
                new SaasProductDocumentCountDto { Kind = "CONTRACT", Label = "Hợp đồng", Count = 0 },
                new SaasProductDocumentCountDto { Kind = "ADDENDUM", Label = "Phụ lục hợp đồng", Count = 0 },
                new SaasProductDocumentCountDto { Kind = "ACCEPTANCE", Label = "Biên bản nghiệm thu", Count = 0 },
                new SaasProductDocumentCountDto { Kind = "INVOICE", Label = "Hóa đơn GTGT", Count = 0 }
            ]
        };
    }

    private async Task<List<SaasSubscription>> LoadSubscriptionsAsync(CancellationToken cancellationToken)
    {
        using var scope = context.DisableSoftDelete();
        return await context.SaasSubscriptions
            .AsNoTracking()
            .AsSplitQuery()
            .Include(s => s.Partner)
                .ThenInclude(p => p!.Industry)
            .Include(s => s.Product)
            .Include(s => s.SaasCategory)
                .ThenInclude(c => c!.CategoryProducts)
                    .ThenInclude(cp => cp.Product)
            .Where(s => s.DeletedAt == null)
            .ToListAsync(cancellationToken);
    }

    private ResolvedPeriod ResolvePeriod(
        DashboardPeriodType periodType,
        int year,
        int? month,
        DateOnly? asOfDate)
    {
        var today = DateOnly.FromDateTime(dateTimeService.SeaNow);
        var referenceToday = asOfDate ?? today;

        if (periodType == DashboardPeriodType.Month)
        {
            var m = month!.Value;
            var from = new DateOnly(year, m, 1);
            var to = new DateOnly(year, m, DateTime.DaysInMonth(year, m));
            var cutoff = to > referenceToday ? referenceToday : to;
            return new ResolvedPeriod(DashboardPeriodType.Month, year, m, from, to, cutoff);
        }

        var yearFrom = new DateOnly(year, 1, 1);
        var yearTo = new DateOnly(year, 12, 31);
        var yearCutoff = yearTo > referenceToday ? referenceToday : yearTo;
        return new ResolvedPeriod(DashboardPeriodType.Year, year, null, yearFrom, yearTo, yearCutoff);
    }

    private static ResolvedPeriod ResolvePreviousYearPeriod(ResolvedPeriod current)
    {
        var prevYear = current.Year - 1;
        if (current.PeriodType == DashboardPeriodType.Month)
        {
            var m = current.Month!.Value;
            var from = new DateOnly(prevYear, m, 1);
            var to = new DateOnly(prevYear, m, DateTime.DaysInMonth(prevYear, m));
            var cutoff = current.CutoffDate.AddYears(-1);
            if (cutoff > to) cutoff = to;
            return new ResolvedPeriod(DashboardPeriodType.Month, prevYear, m, from, to, cutoff);
        }

        var yearFrom = new DateOnly(prevYear, 1, 1);
        var yearTo = new DateOnly(prevYear, 12, 31);
        var yearCutoff = current.CutoffDate.AddYears(-1);
        if (yearCutoff > yearTo) yearCutoff = yearTo;
        return new ResolvedPeriod(DashboardPeriodType.Year, prevYear, null, yearFrom, yearTo, yearCutoff);
    }

    private static bool IsActiveAt(SaasSubscription s, DateOnly date) =>
        s.Status == SaasSubscriptionStatus.ACTIVE &&
        s.StartDate <= date &&
        (!s.EndDate.HasValue || s.EndDate.Value >= date);

    private static bool IsRevenueGeneratingInMonth(SaasSubscription s, DateOnly monthStart, DateOnly effectiveEnd) =>
        s.StartDate <= effectiveEnd &&
        (!s.EndDate.HasValue || s.EndDate.Value >= monthStart) &&
        (s.Status == SaasSubscriptionStatus.ACTIVE || (s.EndDate.HasValue && s.EndDate.Value >= monthStart));

    private static decimal? ComputePortfolioMonthRevenue(
        List<SaasSubscription> subscriptions,
        int year,
        int month,
        DateOnly cutoff)
    {
        var monthStart = new DateOnly(year, month, 1);
        if (monthStart > cutoff)
            return null;

        var monthEnd = new DateOnly(year, month, DateTime.DaysInMonth(year, month));
        var effectiveEnd = monthEnd > cutoff ? cutoff : monthEnd;

        var active = subscriptions.Where(s => IsRevenueGeneratingInMonth(s, monthStart, effectiveEnd)).ToList();
        if (active.Count == 0)
            return monthEnd > cutoff ? null : 0m;

        return SumNullable(active.Select(s => s.Mrr)) ?? 0m;
    }

    private static decimal? ComputeProductMonthRevenue(
        List<SaasSubscription> subscriptions,
        ulong productId,
        int year,
        int month,
        DateOnly cutoff)
    {
        var monthStart = new DateOnly(year, month, 1);
        if (monthStart > cutoff)
            return null;

        var monthEnd = new DateOnly(year, month, DateTime.DaysInMonth(year, month));
        var effectiveEnd = monthEnd > cutoff ? cutoff : monthEnd;

        var allocations = subscriptions
            .Where(s => IsRevenueGeneratingInMonth(s, monthStart, effectiveEnd))
            .SelectMany(GetProductAllocations)
            .Where(a => a.ProductId == productId)
            .ToList();

        if (allocations.Count == 0)
            return monthEnd > cutoff ? null : 0m;

        return SumNullable(allocations.Select(a => a.AllocatedMrr)) ?? 0m;
    }

    private static List<(SaasSubscription Subscription, decimal? AllocatedMrr)> GetProductAllocationsAt(
        List<SaasSubscription> subscriptions,
        ulong productId,
        DateOnly date)
    {
        var result = new List<(SaasSubscription, decimal?)>();
        foreach (var sub in subscriptions)
        {
            if (!IsActiveAt(sub, date))
                continue;

            foreach (var allocation in GetProductAllocations(sub))
            {
                if (allocation.ProductId == productId)
                    result.Add((sub, allocation.AllocatedMrr));
            }
        }

        return result;
    }

    private static bool TouchesProduct(SaasSubscription subscription, ulong productId) =>
        GetProductAllocations(subscription).Any(a => a.ProductId == productId);

    private static IEnumerable<(ulong ProductId, decimal? AllocatedMrr)> GetProductAllocations(SaasSubscription subscription)
    {
        var categoryProducts = subscription.SaasCategory?.CategoryProducts;
        if (categoryProducts is { Count: > 1 })
        {
            var count = categoryProducts.Count;
            foreach (var cp in categoryProducts)
            {
                var weight = cp.RevenueSharePercent.HasValue
                    ? cp.RevenueSharePercent.Value / 100m
                    : 1m / count;
                var allocated = subscription.Mrr.HasValue
                    ? Math.Round(subscription.Mrr.Value * weight, 2, MidpointRounding.AwayFromZero)
                    : (decimal?)null;
                yield return (cp.ProductId, allocated);
            }

            yield break;
        }

        if (subscription.ProductId.HasValue)
        {
            yield return (subscription.ProductId.Value, subscription.Mrr);
            yield break;
        }

        if (categoryProducts is { Count: 1 })
        {
            yield return (categoryProducts[0].ProductId, subscription.Mrr);
        }
    }

    private static SaasCustomerStatusDto ComputeCustomerStatus(
        List<SaasSubscription> subscriptions,
        DateOnly periodFrom,
        DateOnly cutoff)
    {
        var renewalHorizon = cutoff.AddDays(RenewalWindowDays);
        var byCustomer = subscriptions
            .Where(s => s.StartDate <= cutoff)
            .Select(s => (Key: GetCustomerKey(s), Subscription: s))
            .Where(x => x.Key != null)
            .GroupBy(x => x.Key!)
            .ToList();

        var active = 0;
        var newCustomers = 0;
        var renewalDue = 0;
        var churned = 0;

        foreach (var group in byCustomer)
        {
            var customerSubs = group.Select(x => x.Subscription).ToList();
            var activeSubs = customerSubs.Where(s => IsActiveAt(s, cutoff)).ToList();

            if (activeSubs.Count > 0)
            {
                active++;

                var earliestStart = customerSubs.Min(s => s.StartDate);
                if (earliestStart >= periodFrom && earliestStart <= cutoff)
                    newCustomers++;

                if (activeSubs.Any(s => s.EndDate.HasValue && s.EndDate.Value >= cutoff && s.EndDate.Value <= renewalHorizon))
                    renewalDue++;
            }
            else if (customerSubs.Any(s =>
                         s.Status == SaasSubscriptionStatus.CANCELED ||
                         (s.EndDate.HasValue && s.EndDate.Value < cutoff)))
            {
                churned++;
            }
        }

        return new SaasCustomerStatusDto
        {
            Active = active,
            NewCustomers = newCustomers,
            RenewalDue = renewalDue,
            Churned = churned
        };
    }

    private static List<SaasCustomerCardDto> BuildCustomerCards(
        List<SaasSubscription> productSubscriptions,
        ulong productId,
        ResolvedPeriod period,
        Dictionary<ulong, int> projectCountsByPartner,
        Dictionary<string, string> activeProductNamesByCustomer)
    {
        var renewalHorizon = period.CutoffDate.AddDays(RenewalWindowDays);
        var byCustomer = productSubscriptions
            .Where(s => s.StartDate <= period.CutoffDate)
            .Select(s => (Key: GetCustomerKey(s), Subscription: s))
            .Where(x => x.Key != null)
            .GroupBy(x => x.Key!)
            .ToList();

        var cards = new List<SaasCustomerCardDto>(byCustomer.Count);
        foreach (var group in byCustomer)
        {
            var key = group.Key;
            var customerSubs = group.Select(x => x.Subscription).ToList();
            var activeSubs = customerSubs.Where(s => IsActiveAt(s, period.CutoffDate)).ToList();

            var isActive = activeSubs.Count > 0;
            var earliestStart = customerSubs.Min(s => s.StartDate);
            var isNew = isActive && earliestStart >= period.From && earliestStart <= period.CutoffDate;
            var isRenewalDue = isActive && activeSubs.Any(s =>
                s.EndDate.HasValue && s.EndDate.Value >= period.CutoffDate && s.EndDate.Value <= renewalHorizon);
            var isChurned = !isActive && customerSubs.Any(s =>
                s.Status == SaasSubscriptionStatus.CANCELED ||
                (s.EndDate.HasValue && s.EndDate.Value < period.CutoffDate));

            var groupStatus = isChurned ? "CHURNED"
                : isRenewalDue ? "RENEWAL"
                : isNew ? "NEW"
                : "ACTIVE";

            var primarySub = activeSubs
                .OrderByDescending(s => s.Mrr ?? 0m)
                .ThenByDescending(s => s.StartDate)
                .FirstOrDefault()
                ?? customerSubs.OrderByDescending(s => s.StartDate).ThenByDescending(s => s.Id).First();

            var partner = customerSubs.Select(s => s.Partner).FirstOrDefault(p => p != null);
            var customerMrr = isActive
                ? SumNullable(activeSubs
                    .SelectMany(GetProductAllocations)
                    .Where(a => a.ProductId == productId)
                    .Select(a => a.AllocatedMrr))
                : 0m;

            decimal? customerPeriodRevenue = null;
            if (period.PeriodType == DashboardPeriodType.Month)
            {
                customerPeriodRevenue = ComputeProductMonthRevenue(
                    customerSubs, productId, period.Year, period.Month!.Value, period.CutoffDate);
            }
            else
            {
                for (var m = 1; m <= 12; m++)
                {
                    var rev = ComputeProductMonthRevenue(customerSubs, productId, period.Year, m, period.CutoffDate);
                    if (rev.HasValue)
                        customerPeriodRevenue = (customerPeriodRevenue ?? 0m) + rev.Value;
                }
            }

            DateOnly? expiryDate = isActive
                ? activeSubs.Where(s => s.EndDate.HasValue).Select(s => s.EndDate).Min()
                : customerSubs.Where(s => s.EndDate.HasValue).Select(s => s.EndDate).Max();

            var planName = primarySub.SaasCategory?.Name ?? primarySub.PlanTier?.ToString();

            cards.Add(new SaasCustomerCardDto
            {
                Id = partner != null ? partner.Id.ToString() : $"legacy-{primarySub.Id}",
                Company = partner?.Name ?? primarySub.CustomerName,
                Segment = partner?.Industry?.Name,
                GroupStatus = groupStatus,
                PlanName = planName,
                Mrr = customerMrr,
                Revenue = customerPeriodRevenue,
                Projects = partner != null ? projectCountsByPartner.GetValueOrDefault(partner.Id, 0) : null,
                Products = activeProductNamesByCustomer.GetValueOrDefault(key),
                Since = earliestStart,
                ExpiryDate = expiryDate,
                ContactName = partner?.ContactName
            });
        }

        return cards
            .OrderByDescending(c => c.Mrr ?? 0m)
            .ThenByDescending(c => c.Revenue ?? 0m)
            .ThenBy(c => c.Company)
            .ToList();
    }

    private static Dictionary<string, string> BuildActiveProductNamesByCustomer(
        List<SaasSubscription> allSubscriptions,
        DateOnly cutoff)
    {
        var map = new Dictionary<string, HashSet<string>>();
        foreach (var sub in allSubscriptions)
        {
            if (!IsActiveAt(sub, cutoff))
                continue;

            var key = GetCustomerKey(sub);
            if (key == null)
                continue;

            if (!map.TryGetValue(key, out var names))
            {
                names = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
                map[key] = names;
            }

            if (sub.SaasCategory?.CategoryProducts is { Count: > 0 } categoryProducts)
            {
                foreach (var cp in categoryProducts)
                {
                    if (!string.IsNullOrWhiteSpace(cp.Product?.Name))
                        names.Add(cp.Product.Name);
                }
            }
            else if (!string.IsNullOrWhiteSpace(sub.Product?.Name))
            {
                names.Add(sub.Product.Name);
            }
            else if (!string.IsNullOrWhiteSpace(sub.ProductName))
            {
                names.Add(sub.ProductName);
            }
        }

        return map.ToDictionary(
            kv => kv.Key,
            kv => string.Join(", ", kv.Value.OrderBy(n => n)));
    }

    private static List<SaasMixItemDto> BuildPackageMix(List<SaasSubscription> activeSubscriptions)
    {
        if (activeSubscriptions.Count == 0)
            return [];

        var total = activeSubscriptions.Count;
        return activeSubscriptions
            .GroupBy(s => s.SaasCategory?.Name ?? s.PlanTier?.ToString() ?? "Chưa phân loại")
            .Select(g => new SaasMixItemDto
            {
                Label = g.Key,
                Value = Math.Round((decimal)g.Count() / total * 100m, 1)
            })
            .OrderByDescending(x => x.Value)
            .ThenBy(x => x.Label)
            .ToList();
    }

    private static List<SaasMixItemDto> BuildIndustryMix(
        List<SaasSubscription> activeSubscriptions,
        Product product)
    {
        var customerIndustries = activeSubscriptions
            .Where(s => s.Partner?.Industry != null && s.Partner.Industry.DeletedAt == null)
            .GroupBy(s => s.Partner!.Id)
            .Select(g => g.First().Partner!.Industry!.Name)
            .ToList();

        if (customerIndustries.Count == 0)
        {
            customerIndustries = product.ProductPartners
                .Where(pp => pp.Partner != null &&
                             pp.Partner.DeletedAt == null &&
                             pp.Partner.Industry != null &&
                             pp.Partner.Industry.DeletedAt == null)
                .GroupBy(pp => pp.PartnerId)
                .Select(g => g.First().Partner.Industry!.Name)
                .ToList();
        }

        if (customerIndustries.Count == 0)
            return [];

        var total = customerIndustries.Count;
        return customerIndustries
            .GroupBy(name => name)
            .Select(g => new SaasMixItemDto
            {
                Label = g.Key,
                Value = Math.Round((decimal)g.Count() / total * 100m, 1)
            })
            .OrderByDescending(x => x.Value)
            .ThenBy(x => x.Label)
            .ToList();
    }

    private static string? GetCustomerKey(SaasSubscription subscription) =>
        subscription.PartnerId.HasValue
            ? $"P:{subscription.PartnerId.Value}"
            : string.IsNullOrWhiteSpace(subscription.CustomerName)
                ? null
                : $"N:{subscription.CustomerName.Trim().ToLowerInvariant()}";

    private static decimal? SumNullable(IEnumerable<decimal?> values)
    {
        var known = values.Where(v => v.HasValue).ToList();
        return known.Count > 0 ? known.Sum(v => v!.Value) : null;
    }

    private static decimal? PercentChange(decimal? current, decimal? previous) =>
        current.HasValue && previous.HasValue && previous.Value > 0m
            ? Math.Round((current.Value - previous.Value) / previous.Value * 100m, 1)
            : null;

    private static decimal? PercentChange(int? current, int? previous) =>
        current.HasValue && previous.HasValue && previous.Value > 0
            ? Math.Round((decimal)(current.Value - previous.Value) / previous.Value * 100m, 1)
            : null;

    private sealed record ResolvedPeriod(
        DashboardPeriodType PeriodType,
        int Year,
        int? Month,
        DateOnly From,
        DateOnly To,
        DateOnly CutoffDate);
}
