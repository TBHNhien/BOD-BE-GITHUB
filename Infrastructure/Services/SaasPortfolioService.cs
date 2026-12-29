using Application.Common.Localization;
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

        var currency = string.IsNullOrWhiteSpace(query.Currency) ? "VND" : query.Currency.Trim().ToUpperInvariant();
        var subscriptions = currencyMatches
            ? await LoadSubscriptionsAsync(cancellationToken)
            : [];
        var contracts = await LoadContractsAsync(currency, cancellationToken);
        var wonOpportunities = currencyMatches
            ? await LoadWonSaasOpportunitiesAsync(cancellationToken)
            : [];

        // 1. Portfolio-level monthly trend (12 points T1..T12 of selected year)
        var monthlyTrend = new List<SaasMonthlyTrendPointDto>(12);
        decimal? yearTotalRevenue = null;
        decimal? prevYearTotalRevenue = null;

        for (var m = 1; m <= 12; m++)
        {
            var curRev = ComputePortfolioMonthRevenue(subscriptions, period.Year, m, period.CutoffDate);
            var prevRev = ComputePortfolioMonthRevenue(subscriptions, prevPeriod.Year, m, prevPeriod.CutoffDate);
            var (monthCost, monthCollected, monthProfit) = ComputeMonthCostAndCash(
                products, wonOpportunities, subscriptions, contracts, period.Year, m, period.CutoffDate);

            monthlyTrend.Add(new SaasMonthlyTrendPointDto
            {
                Label = $"T{m}/{period.Year}",
                Year = period.Year,
                Month = m,
                Revenue = curRev,
                Cost = monthCost,
                CollectedAmount = monthCollected,
                Profit = monthProfit,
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

            var prodActiveSubscriptions = activeAtCutoff.Where(s => s.ProductId == product.Id).ToList();
            var prodPrevActiveSubscriptions = prevActiveAtCutoff.Where(s => s.ProductId == product.Id).ToList();

            var prodMrr = SumNullable(prodActiveSubscriptions.Select(s => s.Mrr));
            var prodPrevMrr = SumNullable(prodPrevActiveSubscriptions.Select(s => s.Mrr));
            var prodArr = prodMrr.HasValue ? prodMrr.Value * 12m : (decimal?)null;
            var prodPrevArr = prodPrevMrr.HasValue ? prodPrevMrr.Value * 12m : (decimal?)null;

            var prodCustomers = prodActiveSubscriptions
                .Select(s => s.PartnerId)
                .Distinct()
                .Count();
            var prodPrevCustomers = prodPrevActiveSubscriptions
                .Select(s => s.PartnerId)
                .Distinct()
                .Count();

            var group = product.ProductIndustries
                .Where(pi => pi.Industry != null && pi.Industry.DeletedAt == null)
                .OrderBy(pi => pi.Industry.Name)
                .Select(pi => pi.Industry.Name)
                .FirstOrDefault();

            var prodFinancials = ComputeFinancials(
                [product], wonOpportunities, subscriptions, contracts, from: null, period.CutoffDate, currency);
            var prodPeriodFinancials = ComputeFinancials(
                [product], wonOpportunities, subscriptions, contracts, period.From, period.CutoffDate, currency);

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
                MonthlyRevenue = monthlyRevenues,
                Financials = prodFinancials,
                PeriodFinancials = prodPeriodFinancials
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

        var portfolioFinancials = ComputeFinancials(
            products, wonOpportunities, subscriptions, contracts, from: null, period.CutoffDate, currency);
        var portfolioPeriodFinancials = ComputeFinancials(
            products, wonOpportunities, subscriptions, contracts, period.From, period.CutoffDate, currency);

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
                TotalCustomers = customerStatus.TotalActive,
                CustomerGrowthPercent = PercentChange(customerStatus.TotalActive, prevCustomerStatus.TotalActive),
                TotalRevenue = totalRevenue,
                RevenueGrowthPercent = PercentChange(totalRevenue, prevTotalRevenue),
                Mrr = totalMrr,
                MrrGrowthPercent = PercentChange(totalMrr, prevTotalMrr),
                Arr = totalArr,
                ArrGrowthPercent = PercentChange(totalArr, prevTotalArr),
                Financials = portfolioFinancials,
                PeriodFinancials = portfolioPeriodFinancials
            },
            MonthlyTrend = monthlyTrend,
            CustomerStatus = customerStatus.Status,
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
            .FirstOrDefaultAsync(p => p.Id == query.ProductId, cancellationToken);

        if (product == null)
            return null;

        var period = ResolvePeriod(query.PeriodType!.Value, query.Year!.Value, query.Month, query.AsOfDate);
        var prevPeriod = ResolvePreviousYearPeriod(period);
        var currencyMatches = string.IsNullOrWhiteSpace(query.Currency) ||
                              string.Equals(query.Currency.Trim(), "VND", StringComparison.OrdinalIgnoreCase);

        var currency = string.IsNullOrWhiteSpace(query.Currency) ? "VND" : query.Currency.Trim().ToUpperInvariant();
        var allSubscriptions = currencyMatches
            ? await LoadSubscriptionsAsync(cancellationToken)
            : [];
        var productContracts = (await LoadContractsAsync(currency, cancellationToken))
            .Where(c => c.ProductId == product.Id)
            .ToList();
        var productWonOpps = currencyMatches
            ? (await LoadWonSaasOpportunitiesAsync(cancellationToken))
                .Where(o => o.ProductId == product.Id)
                .ToList()
            : [];

        var productSubscriptions = allSubscriptions
            .Where(s => s.ProductId == product.Id)
            .ToList();

        var hasAnySubscription = productSubscriptions.Count > 0;

        // 1. Monthly finance (12 points T1..T12; cost from initialCost/wonOppCost/commission, cashIn from receipts, profit = cashIn - cost)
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
            var (monthCost, monthCashIn, monthProfit) = ComputeMonthCostAndCash(
                [product], productWonOpps, productSubscriptions, productContracts, period.Year, m, period.CutoffDate);

            monthlyFinance.Add(new SaasMonthlyFinancePointDto
            {
                Label = $"T{m}/{period.Year}",
                Year = period.Year,
                Month = m,
                Revenue = curRev,
                Cost = monthCost,
                Profit = monthProfit,
                CashIn = monthCashIn,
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
        var activeSubscriptions = productSubscriptions.Where(s => IsActiveAt(s, period.CutoffDate)).ToList();
        var prevActiveSubscriptions = productSubscriptions.Where(s => IsActiveAt(s, prevPeriod.CutoffDate));

        var mrr = hasAnySubscription ? SumNullable(activeSubscriptions.Select(s => s.Mrr)) : null;
        var prevMrr = hasAnySubscription ? SumNullable(prevActiveSubscriptions.Select(s => s.Mrr)) : null;
        var arr = mrr.HasValue ? mrr.Value * 12m : (decimal?)null;
        var prevArr = prevMrr.HasValue ? prevMrr.Value * 12m : (decimal?)null;

        var ytdStart = new DateOnly(period.Year, 1, 1);
        var prevYtdStart = new DateOnly(prevPeriod.Year, 1, 1);

        var customerStatus = ComputeCustomerStatus(productSubscriptions, period.From, period.CutoffDate);
        var ytdStatus = ComputeCustomerStatus(productSubscriptions, ytdStart, period.CutoffDate);
        var prevYtdStatus = ComputeCustomerStatus(productSubscriptions, prevYtdStart, prevPeriod.CutoffDate);

        // 3. Package mix (all packages of the product; revenue-weighted, 0 when no revenue)
        var productCategories = await context.SaasCategories
            .AsNoTracking()
            .Where(c => c.ProductId == product.Id)
            .OrderBy(c => c.SortOrder)
            .ThenBy(c => c.Name)
            .ThenBy(c => c.Id)
            .ToListAsync(cancellationToken);

        var packageMix = BuildPackageMix(productCategories, productSubscriptions, product.Id, period);

        // 4. Customer cards + Industry mix
        var partnerIds = productSubscriptions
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

        var contactsByPartner = partnerIds.Count > 0
            ? (await context.PartnerContacts
                .AsNoTracking()
                .Where(c => partnerIds.Contains(c.PartnerId))
                .OrderBy(c => c.Name)
                .ThenBy(c => c.Id)
                .Select(c => new Application.Handlers.Partners.DTOs.PartnerContactResponse(
                    c.Id, c.PartnerId, c.Name, c.Title, c.Phone, c.Email, c.Notes, c.CreatedAt, c.LastModifiedAt))
                .ToListAsync(cancellationToken))
                .GroupBy(c => c.PartnerId)
                .ToDictionary(g => g.Key, g => g.ToList())
            : new Dictionary<ulong, List<Application.Handlers.Partners.DTOs.PartnerContactResponse>>();

        var activeProductNamesByCustomer = BuildActiveProductNamesByCustomer(allSubscriptions, period.CutoffDate);
        var customers = BuildCustomerCards(
            productSubscriptions,
            product.Id,
            period,
            projectCountsByPartner,
            activeProductNamesByCustomer,
            contactsByPartner);

        var allIndustries = await context.Industries
            .AsNoTracking()
            .OrderBy(i => i.Name)
            .ThenBy(i => i.Id)
            .ToListAsync(cancellationToken);

        var industryMix = BuildIndustryMix(allIndustries, activeSubscriptions);

        // 5. Financials (cumulative + period) & real contracts summary
        var productFinancials = ComputeFinancials(
            [product], productWonOpps, productSubscriptions, productContracts, from: null, period.CutoffDate, currency);
        var productPeriodFinancials = ComputeFinancials(
            [product], productWonOpps, productSubscriptions, productContracts, period.From, period.CutoffDate, currency);

        var confirmedContracts = productContracts
            .Where(c => c.Status == SaasContractStatus.CONFIRMED && c.SignedAt <= period.CutoffDate)
            .ToList();
        var contracts = new SaasProductContractsDto
        {
            Total = productContracts.Count(c => c.SignedAt <= period.CutoffDate),
            Active = confirmedContracts.Count,
            ActiveValue = productFinancials.ContractValue,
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
                InitialCost = product.InitialCost,
                InitialCostDate = product.InitialCostDate,
                InitialCostNote = product.InitialCostNote,
                Version = null,
                VersionDate = null,
                RoadmapLabel = null
            },
            Kpi = new SaasProductKpiDto
            {
                Customers = customerStatus.TotalActive,
                CustomerGrowthPercent = PercentChange(customerStatus.TotalActive, prevYtdStatus.TotalActive),
                NewCustomersYtd = ytdStatus.TotalNew,
                NewCustomersGrowthPercent = PercentChange(ytdStatus.TotalNew, prevYtdStatus.TotalNew),
                RenewalDue = customerStatus.Status.RenewalDue,
                Churned = customerStatus.Status.Churned,
                ChurnedDeltaPercent = PercentChange(customerStatus.Status.Churned, prevYtdStatus.Status.Churned),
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
                ActiveUsers = SumNullableInt(activeSubscriptions.Select(s => s.AccountCount)),
                UptimePercent = null,
                AvgLatencyMs = null,
                NpsScore = null
            },
            PackageMix = packageMix,
            IndustryMix = industryMix,
            RoadmapItems = [],
            CustomerStatus = customerStatus.Status,
            Customers = customers,
            Pnl = new SaasProductPnlDto
            {
                Revenue = periodRevenue,
                DirectCost = null,
                Opex = null,
                Profit = productFinancials.Profit,
                MarginPercent = productFinancials.CollectedAmount > 0m && productFinancials.Profit.HasValue
                    ? Math.Round(productFinancials.Profit.Value / productFinancials.CollectedAmount * 100m, 1)
                    : null,
                DirectCostPercent = null,
                OpexPercent = null
            },
            Financials = productFinancials,
            PeriodFinancials = productPeriodFinancials,
            MonthlyFinance = monthlyFinance,
            Contracts = contracts,
            Documents =
            [
                new SaasProductDocumentCountDto { Kind = "CONTRACT", Label = L.Get("SaasDocKind_Contract"), Count = 0 },
                new SaasProductDocumentCountDto { Kind = "ADDENDUM", Label = L.Get("SaasDocKind_Addendum"), Count = 0 },
                new SaasProductDocumentCountDto { Kind = "ACCEPTANCE", Label = L.Get("SaasDocKind_Acceptance"), Count = 0 },
                new SaasProductDocumentCountDto { Kind = "INVOICE", Label = L.Get("SaasDocKind_Invoice"), Count = 0 }
            ]
        };
    }

    private Task<List<SaasSubscription>> LoadSubscriptionsAsync(CancellationToken cancellationToken) =>
        context.SaasSubscriptions
            .AsNoTracking()
            .AsSplitQuery()
            .WithAssignedPackage()
            .Include(s => s.Partner)
                .ThenInclude(p => p!.Industry)
            .Include(s => s.Product)
            .Include(s => s.SaasCategory)
            .ToListAsync(cancellationToken);

    private async Task<List<SaasContract>> LoadContractsAsync(string currency, CancellationToken cancellationToken)
    {
        using var scope = context.DisableSoftDelete();
        return await context.SaasContracts
            .AsNoTracking()
            .AsSplitQuery()
            .Include(c => c.PaymentSchedules.Where(s => s.DeletedAt == null))
                .ThenInclude(s => s.Receipts.Where(r => r.DeletedAt == null && !r.IsVoided))
            .Where(c => c.DeletedAt == null
                        && c.Currency.ToUpper() == currency
                        && c.Product != null && c.Product.DeletedAt == null
                        && c.Subscription != null && c.Subscription.DeletedAt == null)
            .ToListAsync(cancellationToken);
    }

    private async Task<List<WonSaasOpportunityProjection>> LoadWonSaasOpportunitiesAsync(CancellationToken cancellationToken)
    {
        using var scope = context.DisableSoftDelete();
        return await context.CrmOpportunities
            .AsNoTracking()
            .Where(o => o.DeletedAt == null
                        && o.Stage == CrmPipelineStage.CLOSED_WON
                        && (o.SaasContract != null || o.SaasSubscriptionId != null || o.NeedDescription == nameof(CrmLeadNeedType.SAAS)))
            .Select(o => new WonSaasOpportunityProjection(
                o.Id,
                o.SaasContract != null && o.SaasContract.DeletedAt == null
                    ? o.SaasContract.ProductId
                    : (o.SaasSubscription != null && o.SaasSubscription.DeletedAt == null ? o.SaasSubscription.ProductId : null),
                o.ClosedAt,
                o.Cost))
            .ToListAsync(cancellationToken);
    }

    private static SaasFinancialsDto ComputeFinancials(
        List<Product> products,
        List<WonSaasOpportunityProjection> wonOpportunities,
        List<SaasSubscription> subscriptions,
        List<SaasContract> contracts,
        DateOnly? from,
        DateOnly cutoffDate,
        string currency)
    {
        var productIds = products.Select(p => p.Id).ToHashSet();
        var missingCostCount = 0;

        decimal knownInitialCost = 0m;
        var hasKnownInitialCost = false;
        foreach (var p in products)
        {
            if (!p.InitialCost.HasValue)
            {
                missingCostCount++;
                continue;
            }

            if (p.InitialCostDate.HasValue &&
                p.InitialCostDate.Value <= cutoffDate &&
                (!from.HasValue || p.InitialCostDate.Value >= from.Value))
            {
                knownInitialCost += p.InitialCost.Value;
                hasKnownInitialCost = true;
            }
        }

        var scopedOpps = wonOpportunities
            .Where(o => o.ProductId.HasValue
                        && productIds.Contains(o.ProductId.Value)
                        && o.ClosedAt.HasValue
                        && o.ClosedAt.Value <= cutoffDate
                        && (!from.HasValue || o.ClosedAt.Value >= from.Value))
            .ToList();

        decimal knownWonOppCost = 0m;
        var hasKnownWonOppCost = false;
        foreach (var opp in scopedOpps)
        {
            if (!opp.Cost.HasValue)
            {
                missingCostCount++;
                continue;
            }

            knownWonOppCost += opp.Cost.Value;
            hasKnownWonOppCost = true;
        }

        decimal? initialCost = products.Count == 0
            ? 0m
            : hasKnownInitialCost
                ? knownInitialCost
                : products.All(p => p.InitialCost.HasValue) ? 0m : null;

        decimal? wonOpportunityCost = scopedOpps.Count == 0
            ? 0m
            : hasKnownWonOppCost
                ? knownWonOppCost
                : null;

        var commissionCost = SumCommission(subscriptions, productIds, from, cutoffDate);
        var knownCostSubtotal = (initialCost ?? 0m) + (wonOpportunityCost ?? 0m) + commissionCost;
        var isCostComplete = missingCostCount == 0;
        decimal? totalCost = isCostComplete ? knownCostSubtotal : null;

        var confirmedProductContracts = contracts
            .Where(c => c.Status == SaasContractStatus.CONFIRMED && productIds.Contains(c.ProductId))
            .ToList();

        var scopedContracts = confirmedProductContracts
            .Where(c => c.SignedAt <= cutoffDate && (!from.HasValue || c.SignedAt >= from.Value))
            .ToList();

        var contractValue = scopedContracts.Sum(c => c.ContractValue);
        var scheduledAmount = scopedContracts
            .SelectMany(c => c.PaymentSchedules)
            .Where(s => s.DeletedAt == null)
            .Sum(s => s.Amount);
        var unscheduledAmount = Math.Max(0m, contractValue - scheduledAmount);

        var receiptContractPool = from.HasValue ? confirmedProductContracts : scopedContracts;
        var collectedAmount = receiptContractPool
            .SelectMany(c => c.PaymentSchedules)
            .Where(s => s.DeletedAt == null)
            .SelectMany(s => s.Receipts)
            .Where(r => r.DeletedAt == null
                        && !r.IsVoided
                        && r.ReceivedDate <= cutoffDate
                        && (!from.HasValue || r.ReceivedDate >= from.Value))
            .Sum(r => r.Amount);

        var outstandingAmount = Math.Max(0m, contractValue - collectedAmount);
        decimal? profit = totalCost.HasValue ? collectedAmount - totalCost.Value : null;

        return new SaasFinancialsDto
        {
            From = from,
            CutoffDate = cutoffDate,
            Currency = currency,
            InitialCost = initialCost,
            WonOpportunityCost = wonOpportunityCost,
            CommissionCost = commissionCost,
            TotalCost = totalCost,
            KnownCostSubtotal = knownCostSubtotal,
            IsCostComplete = isCostComplete,
            MissingCostCount = missingCostCount,
            ContractValue = contractValue,
            CollectedAmount = collectedAmount,
            OutstandingAmount = outstandingAmount,
            ScheduledAmount = scheduledAmount,
            UnscheduledAmount = unscheduledAmount,
            Profit = profit
        };
    }

    private static decimal SumCommission(
        List<SaasSubscription> subscriptions, HashSet<ulong> productIds, DateOnly? from, DateOnly to) =>
        subscriptions
            .Where(s => s.ProductId.HasValue
                        && productIds.Contains(s.ProductId.Value)
                        && s.StartDate <= to
                        && (!from.HasValue || s.StartDate >= from.Value))
            .Sum(s => s.CommissionAmount ?? 0m);

    private static (decimal? Cost, decimal? Collected, decimal? Profit) ComputeMonthCostAndCash(
        List<Product> products,
        List<WonSaasOpportunityProjection> wonOpportunities,
        List<SaasSubscription> subscriptions,
        List<SaasContract> contracts,
        int year,
        int month,
        DateOnly cutoff)
    {
        var monthStart = new DateOnly(year, month, 1);
        if (monthStart > cutoff)
            return (null, null, null);

        var monthEnd = new DateOnly(year, month, DateTime.DaysInMonth(year, month));
        var effectiveEnd = monthEnd > cutoff ? cutoff : monthEnd;
        var productIds = products.Select(p => p.Id).ToHashSet();

        var initialCost = products
            .Where(p => p.InitialCost.HasValue
                        && p.InitialCostDate.HasValue
                        && p.InitialCostDate.Value >= monthStart
                        && p.InitialCostDate.Value <= effectiveEnd)
            .Sum(p => p.InitialCost!.Value);

        var oppCost = wonOpportunities
            .Where(o => o.ProductId.HasValue
                        && productIds.Contains(o.ProductId.Value)
                        && o.Cost.HasValue
                        && o.ClosedAt.HasValue
                        && o.ClosedAt.Value >= monthStart
                        && o.ClosedAt.Value <= effectiveEnd)
            .Sum(o => o.Cost!.Value);

        var totalCost = initialCost + oppCost + SumCommission(subscriptions, productIds, monthStart, effectiveEnd);

        var collected = contracts
            .Where(c => c.Status == SaasContractStatus.CONFIRMED && productIds.Contains(c.ProductId))
            .SelectMany(c => c.PaymentSchedules)
            .Where(s => s.DeletedAt == null)
            .SelectMany(s => s.Receipts)
            .Where(r => r.DeletedAt == null
                        && !r.IsVoided
                        && r.ReceivedDate >= monthStart
                        && r.ReceivedDate <= effectiveEnd)
            .Sum(r => r.Amount);

        return (totalCost, collected, collected - totalCost);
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
        s.Status.IsOperational() &&
        s.StartDate <= date &&
        (!s.EndDate.HasValue || s.EndDate.Value >= date);

    private static bool IsRevenueGeneratingInMonth(SaasSubscription s, DateOnly monthStart, DateOnly effectiveEnd) =>
        s.StartDate <= effectiveEnd &&
        (!s.EndDate.HasValue || s.EndDate.Value >= monthStart) &&
        (s.Status.IsOperational() || (s.EndDate.HasValue && s.EndDate.Value >= monthStart));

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

        var monthlySubscriptions = subscriptions
            .Where(s => s.ProductId == productId && IsRevenueGeneratingInMonth(s, monthStart, effectiveEnd))
            .ToList();

        if (monthlySubscriptions.Count == 0)
            return monthEnd > cutoff ? null : 0m;

        return SumNullable(monthlySubscriptions.Select(s => s.Mrr)) ?? 0m;
    }

    private static CustomerStatusBreakdown ComputeCustomerStatus(
        List<SaasSubscription> subscriptions,
        DateOnly periodFrom,
        DateOnly cutoff)
    {
        var renewalHorizon = cutoff.AddDays(RenewalWindowDays);
        var byCustomer = subscriptions
            .Where(s => s.StartDate <= cutoff)
            .GroupBy(s => s.PartnerId!.Value)
            .ToList();

        var totalActive = 0;
        var totalNew = 0;
        var active = 0;
        var newCustomers = 0;
        var renewalDue = 0;
        var churned = 0;

        foreach (var group in byCustomer)
        {
            var customerSubs = group.ToList();
            var activeSubs = customerSubs.Where(s => IsActiveAt(s, cutoff)).ToList();

            if (activeSubs.Count > 0)
            {
                totalActive++;

                var earliestStart = customerSubs.Min(s => s.StartDate);
                var isNew = earliestStart >= periodFrom && earliestStart <= cutoff;
                if (isNew)
                    totalNew++;

                var isRenewalDue = activeSubs.Any(s =>
                    s.EndDate.HasValue && s.EndDate.Value >= cutoff && s.EndDate.Value <= renewalHorizon);

                // Mutually-exclusive bucket matching BuildCustomerCards: RENEWAL > NEW > ACTIVE
                if (isRenewalDue)
                    renewalDue++;
                else if (isNew)
                    newCustomers++;
                else
                    active++;
            }
            else if (customerSubs.Any(s =>
                         !s.Status.IsOperational() ||
                         (s.EndDate.HasValue && s.EndDate.Value < cutoff)))
            {
                churned++;
            }
        }

        return new CustomerStatusBreakdown(
            totalActive,
            totalNew,
            new SaasCustomerStatusDto
            {
                Total = totalActive + churned,
                TotalActive = totalActive,
                Active = active,
                NewCustomers = newCustomers,
                RenewalDue = renewalDue,
                Churned = churned
            });
    }

    private static List<SaasCustomerCardDto> BuildCustomerCards(
        List<SaasSubscription> productSubscriptions,
        ulong productId,
        ResolvedPeriod period,
        Dictionary<ulong, int> projectCountsByPartner,
        Dictionary<ulong, string> activeProductNamesByCustomer,
        Dictionary<ulong, List<Application.Handlers.Partners.DTOs.PartnerContactResponse>> contactsByPartner)
    {
        var renewalHorizon = period.CutoffDate.AddDays(RenewalWindowDays);
        var byCustomer = productSubscriptions
            .Where(s => s.StartDate <= period.CutoffDate)
            .GroupBy(s => s.PartnerId!.Value)
            .ToList();

        var cards = new List<SaasCustomerCardDto>(byCustomer.Count);
        foreach (var group in byCustomer)
        {
            var partnerId = group.Key;
            var customerSubs = group.ToList();
            var activeSubs = customerSubs.Where(s => IsActiveAt(s, period.CutoffDate)).ToList();

            var isActive = activeSubs.Count > 0;
            var earliestStart = customerSubs.Min(s => s.StartDate);
            var isNew = isActive && earliestStart >= period.From && earliestStart <= period.CutoffDate;
            var isRenewalDue = isActive && activeSubs.Any(s =>
                s.EndDate.HasValue && s.EndDate.Value >= period.CutoffDate && s.EndDate.Value <= renewalHorizon);
            var isChurned = !isActive && customerSubs.Any(s =>
                !s.Status.IsOperational() ||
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

            var partner = primarySub.Partner!;
            var customerMrr = isActive ? SumNullable(activeSubs.Select(s => s.Mrr)) : 0m;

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

            var customerAccountCount = isActive
                ? SumNullableInt(activeSubs.Select(s => s.AccountCount))
                : null;

            cards.Add(new SaasCustomerCardDto
            {
                Id = partnerId.ToString(),
                Company = partner.Name,
                Segment = partner.Industry?.Name,
                GroupStatus = groupStatus,
                PlanName = primarySub.SaasCategory!.Name,
                AccountCount = customerAccountCount,
                Mrr = customerMrr,
                Revenue = customerPeriodRevenue,
                Projects = projectCountsByPartner.GetValueOrDefault(partnerId),
                Products = activeProductNamesByCustomer.GetValueOrDefault(partnerId),
                Since = earliestStart,
                ExpiryDate = expiryDate,
                RepresentativeName = partner.RepresentativeName,
                Contacts = contactsByPartner.GetValueOrDefault(partnerId, [])
            });
        }

        return cards
            .OrderByDescending(c => c.Mrr ?? 0m)
            .ThenByDescending(c => c.Revenue ?? 0m)
            .ThenBy(c => c.Company)
            .ToList();
    }

    private static Dictionary<ulong, string> BuildActiveProductNamesByCustomer(
        List<SaasSubscription> allSubscriptions,
        DateOnly cutoff) =>
        allSubscriptions
            .Where(s => IsActiveAt(s, cutoff))
            .GroupBy(s => s.PartnerId!.Value)
            .ToDictionary(
                g => g.Key,
                g => string.Join(", ", g.Select(s => s.Product!.Name)
                    .Distinct(StringComparer.OrdinalIgnoreCase)
                    .OrderBy(name => name)));

    private static List<SaasMixItemDto> BuildPackageMix(
        List<SaasCategory> productCategories,
        List<SaasSubscription> productSubscriptions,
        ulong productId,
        ResolvedPeriod period)
    {
        if (productCategories.Count == 0)
            return [];

        var statsByCategoryId = productSubscriptions
            .Select(s => (
                Subscription: s,
                Revenue: ComputeSubscriptionPeriodRevenue(s, productId, period),
                IsActive: IsActiveAt(s, period.CutoffDate)))
            .Where(x => (x.Revenue ?? 0m) > 0m || x.IsActive)
            .GroupBy(x => x.Subscription.SaasCategoryId!.Value)
            .ToDictionary(
                g => g.Key,
                g => (
                    Amount: g.Sum(x => x.Revenue ?? 0m),
                    Count: g.Count()));

        var totalAmount = productCategories.Sum(c => statsByCategoryId.GetValueOrDefault(c.Id).Amount);

        return productCategories
            .Select(c =>
            {
                var (amount, count) = statsByCategoryId.GetValueOrDefault(c.Id);
                return (
                    Category: c,
                    Item: new SaasMixItemDto
                    {
                        Label = c.Name,
                        Value = totalAmount > 0m
                            ? Math.Round(amount / totalAmount * 100m, 1)
                            : 0m,
                        Amount = amount,
                        Count = count
                    });
            })
            .OrderByDescending(x => x.Item.Amount ?? 0m)
            .ThenByDescending(x => x.Item.Value)
            .ThenBy(x => x.Category.SortOrder)
            .ThenBy(x => x.Item.Label)
            .Select(x => x.Item)
            .ToList();
    }

    private static decimal? ComputeSubscriptionPeriodRevenue(
        SaasSubscription subscription,
        ulong productId,
        ResolvedPeriod period)
    {
        if (period.PeriodType == DashboardPeriodType.Month)
            return ComputeProductMonthRevenue([subscription], productId, period.Year, period.Month!.Value, period.CutoffDate);

        decimal? total = null;
        for (var m = 1; m <= 12; m++)
        {
            var rev = ComputeProductMonthRevenue([subscription], productId, period.Year, m, period.CutoffDate);
            if (rev.HasValue)
                total = (total ?? 0m) + rev.Value;
        }

        return total;
    }

    private static List<SaasMixItemDto> BuildIndustryMix(
        List<Industry> allIndustries,
        List<SaasSubscription> activeSubscriptions)
    {
        var industryIds = allIndustries.Select(i => i.Id).ToHashSet();
        var countByIndustryId = new Dictionary<ulong, int>();
        var uncategorizedCount = 0;

        foreach (var customerGroup in activeSubscriptions.GroupBy(s => s.PartnerId!.Value))
        {
            var industry = customerGroup.First().Partner!.Industry;
            if (industry != null && industry.DeletedAt == null && industryIds.Contains(industry.Id))
                countByIndustryId[industry.Id] = countByIndustryId.GetValueOrDefault(industry.Id) + 1;
            else
                uncategorizedCount++;
        }

        var total = countByIndustryId.Values.Sum() + uncategorizedCount;

        var items = allIndustries
            .Select(i =>
            {
                var count = countByIndustryId.GetValueOrDefault(i.Id);
                return new SaasMixItemDto
                {
                    Label = i.Name,
                    Value = total > 0 ? Math.Round((decimal)count / total * 100m, 1) : 0m,
                    Amount = null,
                    Count = count
                };
            })
            .ToList();

        if (uncategorizedCount > 0)
        {
            items.Add(new SaasMixItemDto
            {
                Label = L.Get("Common_Uncategorized"),
                Value = Math.Round((decimal)uncategorizedCount / total * 100m, 1),
                Amount = null,
                Count = uncategorizedCount
            });
        }

        return items
            .OrderByDescending(x => x.Count ?? 0)
            .ThenByDescending(x => x.Value)
            .ThenBy(x => x.Label)
            .ToList();
    }

    private static decimal? SumNullable(IEnumerable<decimal?> values)
    {
        var known = values.Where(v => v.HasValue).ToList();
        return known.Count > 0 ? known.Sum(v => v!.Value) : null;
    }

    private static int? SumNullableInt(IEnumerable<int?> values)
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

    private sealed record WonSaasOpportunityProjection(
        ulong Id,
        ulong? ProductId,
        DateOnly? ClosedAt,
        decimal? Cost);

    private sealed record CustomerStatusBreakdown(
        int TotalActive,
        int TotalNew,
        SaasCustomerStatusDto Status);
}
