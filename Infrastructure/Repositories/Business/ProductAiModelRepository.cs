using Application.Handlers.Products.DTOs;
using Application.Handlers.Products.Queries.GetProductDetailAiAnalytics;
using Application.Interfaces.Repositories.Business;
using Domain.Entities.Business;
using Domain.Enums;
using Infrastructure.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;

namespace Infrastructure.Repositories.Business;

public class ProductAiModelRepository(IDbContextResolver dbContextResolver)
    : BaseRepository<ProductAiModel>(dbContextResolver), IProductAiModelRepository
{
    public async Task<List<ProductAiModelResponse>> GetByProductWithSummaryAsync(
        ulong productId,
        string? status,
        DateOnly? fromDate,
        DateOnly? toDate,
        CancellationToken cancellationToken = default)
    {
        var db = GetDbContext();

        var modelsQuery = db.ProductAiModels.AsNoTracking()
            .Where(m => m.ProductId == productId);

        if (!string.IsNullOrEmpty(status))
            modelsQuery = modelsQuery.Where(m => m.Status == status);

        var models = await modelsQuery
            .OrderBy(m => m.Id)
            .ToListAsync(cancellationToken);

        if (models.Count == 0)
            return [];

        var summaries = await LoadSummariesByModelsAsync(models, fromDate, toDate, cancellationToken);

        return models
            .Select(m => ProductAiModelResponse.FromEntity(
                m,
                summaries.GetValueOrDefault(m.Id, ProductAiUsageSummaryDto.Empty)))
            .ToList();
    }

    public async Task<ProductAiModelResponse?> GetDetailsWithSummaryAsync(
        ulong productId,
        ulong aiModelId,
        DateOnly? fromDate,
        DateOnly? toDate,
        CancellationToken cancellationToken = default)
    {
        var db = GetDbContext();

        var model = await db.ProductAiModels.AsNoTracking()
            .FirstOrDefaultAsync(m => m.ProductId == productId && m.Id == aiModelId, cancellationToken);

        if (model == null)
            return null;

        var summaries = await LoadSummariesByModelsAsync([model], fromDate, toDate, cancellationToken);
        return ProductAiModelResponse.FromEntity(
            model,
            summaries.GetValueOrDefault(model.Id, ProductAiUsageSummaryDto.Empty));
    }

    public async Task<ProductDetailAiAnalyticsResponse> GetProductDetailAiAnalyticsAsync(
        GetProductDetailAiAnalyticsQuery query,
        CancellationToken cancellationToken = default)
    {
        var db = GetDbContext();
        var period = ResolvePeriod(query);

        var modelsQuery = db.ProductAiModels.AsNoTracking()
            .Where(m => m.ProductId == query.ProductId);

        if (query.AiModelId.HasValue)
            modelsQuery = modelsQuery.Where(m => m.Id == query.AiModelId.Value);

        var models = await modelsQuery
            .OrderBy(m => m.Id)
            .ToListAsync(cancellationToken);

        var modelIds = models.Select(m => m.Id).ToArray();
        var modelById = models.ToDictionary(m => m.Id);

        var dailyRows = modelIds.Length == 0
            ? []
            : await db.ProductAiUsages.AsNoTracking()
                .Where(u => modelIds.Contains(u.ProductAiModelId) &&
                            u.UsageDate >= period.FromDate &&
                            u.UsageDate <= period.ToDate)
                .GroupBy(u => new { u.ProductAiModelId, u.UsageDate, u.Currency })
                .Select(g => new DailyDetailUsageRow(
                    g.Key.ProductAiModelId,
                    g.Key.UsageDate,
                    g.Key.Currency,
                    g.Sum(x => (long)x.RequestCount),
                    g.Sum(x => (long)x.ErrorCount),
                    g.Sum(x => x.InputTokens),
                    g.Sum(x => x.CachedInputTokens),
                    g.Sum(x => x.OutputTokens),
                    g.Sum(x => x.InputCost),
                    g.Sum(x => x.CachedInputCost),
                    g.Sum(x => x.OutputCost),
                    g.Sum(x => x.Cost)))
                .ToListAsync(cancellationToken);

        var compareRows = modelIds.Length == 0
            ? []
            : await db.ProductAiUsages.AsNoTracking()
                .Where(u => modelIds.Contains(u.ProductAiModelId) &&
                            u.UsageDate >= period.CompareFromDate &&
                            u.UsageDate <= period.CompareToDate)
                .GroupBy(u => new { u.ProductAiModelId, u.Currency })
                .Select(g => new CompareDetailUsageRow(
                    g.Key.ProductAiModelId,
                    g.Key.Currency,
                    g.Sum(x => (long)x.RequestCount),
                    g.Sum(x => x.InputTokens + x.CachedInputTokens + x.OutputTokens),
                    g.Sum(x => x.Cost)))
                .ToListAsync(cancellationToken);

        var taskRows = modelIds.Length == 0
            ? []
            : await db.ProductAiUsages.AsNoTracking()
                .Where(u => modelIds.Contains(u.ProductAiModelId) &&
                            u.UsageDate >= period.FromDate &&
                            u.UsageDate <= period.ToDate)
                .GroupBy(u => new { u.ProductAiModelId, u.TaskName, u.Currency })
                .Select(g => new TaskDetailUsageRow(
                    g.Key.ProductAiModelId,
                    g.Key.TaskName,
                    g.Key.Currency,
                    g.Sum(x => (long)x.RequestCount),
                    g.Sum(x => (long)x.ErrorCount),
                    g.Sum(x => x.InputTokens),
                    g.Sum(x => x.CachedInputTokens),
                    g.Sum(x => x.OutputTokens),
                    g.Sum(x => x.InputCost),
                    g.Sum(x => x.CachedInputCost),
                    g.Sum(x => x.OutputCost),
                    g.Sum(x => x.Cost)))
                .ToListAsync(cancellationToken);

        // Determine primary currency (currency with highest total cost, fallback to first model's currency or USD)
        var primaryCurrency = dailyRows
            .GroupBy(r => r.Currency)
            .OrderByDescending(g => g.Sum(x => x.TotalCost))
            .ThenBy(g => g.Key)
            .Select(g => g.Key)
            .FirstOrDefault()
            ?? models.FirstOrDefault()?.Currency
            ?? "USD";

        long totalRequests = dailyRows.Sum(r => r.RequestCount);
        long compareRequests = compareRows.Sum(r => r.RequestCount);
        long totalErrors = dailyRows.Sum(r => r.ErrorCount);
        long totalInTokens = dailyRows.Sum(r => r.InputTokens);
        long totalCachedTokens = dailyRows.Sum(r => r.CachedInputTokens);
        long totalOutTokens = dailyRows.Sum(r => r.OutputTokens);
        long totalTokens = totalInTokens + totalCachedTokens + totalOutTokens;
        long compareTokens = compareRows.Sum(r => r.TotalTokens);

        // Costs by currency
        var allCurrencies = dailyRows.Select(r => r.Currency)
            .Union(compareRows.Select(r => r.Currency))
            .Union(models.Select(m => m.Currency))
            .Distinct()
            .OrderBy(c => c)
            .ToList();

        var costsByCurrency = allCurrencies.Select(currency =>
        {
            var curRows = dailyRows.Where(r => r.Currency == currency).ToList();
            var cmpRows = compareRows.Where(r => r.Currency == currency).ToList();
            var curReqs = curRows.Sum(r => r.RequestCount);
            var inCost = curRows.Sum(r => r.InputCost);
            var cachedCost = curRows.Sum(r => r.CachedInputCost);
            var outCost = curRows.Sum(r => r.OutputCost);
            var totCost = curRows.Sum(r => r.TotalCost);
            var cmpCost = cmpRows.Sum(r => r.TotalCost);
            var savings = curRows.Sum(r =>
            {
                var m = modelById[r.ProductAiModelId];
                return ProductAiValidationRules.CalculateEstimatedCacheSavings(
                    r.CachedInputTokens, m.InputPricePerMillion, m.CachedInputPricePerMillion);
            });

            return new ProductDetailCurrencyCostSummaryDto(
                Currency: currency,
                InputCost: inCost,
                CachedInputCost: cachedCost,
                OutputCost: outCost,
                TotalCost: totCost,
                CompareTotalCost: cmpCost,
                GrowthPercent: CalculateGrowthPercent(totCost, cmpCost),
                EstimatedCacheSavings: savings,
                AvgCostPer1kRequests: curReqs > 0 ? Math.Round(totCost / curReqs * 1000m, 6) : null);
        }).ToList();

        var primarySummary = costsByCurrency.FirstOrDefault(c => c.Currency == primaryCurrency)
            ?? new ProductDetailCurrencyCostSummaryDto(primaryCurrency, 0m, 0m, 0m, 0m, 0m, 0m, 0m, null);

        var kpis = new ProductDetailAiKpisDto(
            TotalModels: models.Count,
            ActiveModels: models.Count(m => m.Status == "ACTIVE"),
            TotalRequests: totalRequests,
            CompareRequests: compareRequests,
            RequestGrowthPercent: CalculateGrowthPercent(totalRequests, compareRequests),
            TotalErrors: totalErrors,
            SuccessRatePercent: CalculateSuccessRate(totalRequests, totalErrors),
            InputTokens: totalInTokens,
            CachedInputTokens: totalCachedTokens,
            OutputTokens: totalOutTokens,
            TotalTokens: totalTokens,
            CompareTokens: compareTokens,
            TokenGrowthPercent: CalculateGrowthPercent(totalTokens, compareTokens),
            CacheHitRatePercent: CalculateCacheHitRate(totalInTokens, totalCachedTokens),
            AvgTokensPerRequest: totalRequests > 0 ? totalTokens / totalRequests : 0L,
            PrimaryCurrency: primaryCurrency,
            InputCost: primarySummary.InputCost,
            CachedInputCost: primarySummary.CachedInputCost,
            OutputCost: primarySummary.OutputCost,
            TotalCost: primarySummary.TotalCost,
            CompareTotalCost: primarySummary.CompareTotalCost,
            CostGrowthPercent: primarySummary.GrowthPercent,
            EstimatedCacheSavings: primarySummary.EstimatedCacheSavings,
            AvgCostPer1kRequests: primarySummary.AvgCostPer1kRequests,
            CostsByCurrency: costsByCurrency);

        // 3-Tier Breakdown (INPUT / CACHED_INPUT / OUTPUT) treated with equal priority
        var tierTotalCost = primarySummary.TotalCost;
        var tokenTierBreakdown = new List<ProductAiTokenTierSliceDto>
        {
            new(
                Tier: "INPUT",
                Label: "Input",
                Tokens: totalInTokens,
                TokenSharePercent: CalculateSharePercent(totalInTokens, totalTokens),
                Cost: primarySummary.InputCost,
                CostSharePercent: CalculateSharePercent(primarySummary.InputCost, tierTotalCost),
                CostsByCurrency: costsByCurrency
                    .Where(c => c.InputCost > 0m || c.Currency == primaryCurrency)
                    .Select(c => new CurrencyAmountDto(c.Currency, c.InputCost))
                    .ToList()),
            new(
                Tier: "CACHED_INPUT",
                Label: "Cached Input",
                Tokens: totalCachedTokens,
                TokenSharePercent: CalculateSharePercent(totalCachedTokens, totalTokens),
                Cost: primarySummary.CachedInputCost,
                CostSharePercent: CalculateSharePercent(primarySummary.CachedInputCost, tierTotalCost),
                CostsByCurrency: costsByCurrency
                    .Where(c => c.CachedInputCost > 0m || c.Currency == primaryCurrency)
                    .Select(c => new CurrencyAmountDto(c.Currency, c.CachedInputCost))
                    .ToList()),
            new(
                Tier: "OUTPUT",
                Label: "Output",
                Tokens: totalOutTokens,
                TokenSharePercent: CalculateSharePercent(totalOutTokens, totalTokens),
                Cost: primarySummary.OutputCost,
                CostSharePercent: CalculateSharePercent(primarySummary.OutputCost, tierTotalCost),
                CostsByCurrency: costsByCurrency
                    .Where(c => c.OutputCost > 0m || c.Currency == primaryCurrency)
                    .Select(c => new CurrencyAmountDto(c.Currency, c.OutputCost))
                    .ToList())
        };

        // Model Breakdown (includes all attached models, even 0-usage ones)
        var currencyTotalCostMap = costsByCurrency.ToDictionary(c => c.Currency, c => c.TotalCost);
        var dailyByModel = dailyRows.GroupBy(r => r.ProductAiModelId).ToDictionary(g => g.Key, g => g.ToList());

        var modelBreakdown = models
            .Select(m =>
            {
                var rows = dailyByModel.GetValueOrDefault(m.Id) ?? [];
                var reqs = rows.Sum(r => r.RequestCount);
                var errs = rows.Sum(r => r.ErrorCount);
                var inTok = rows.Sum(r => r.InputTokens);
                var cacheTok = rows.Sum(r => r.CachedInputTokens);
                var outTok = rows.Sum(r => r.OutputTokens);
                var totTok = inTok + cacheTok + outTok;
                var inCost = rows.Sum(r => r.InputCost);
                var cacheCost = rows.Sum(r => r.CachedInputCost);
                var outCost = rows.Sum(r => r.OutputCost);
                var totCost = rows.Sum(r => r.TotalCost);
                var currencyTotal = currencyTotalCostMap.GetValueOrDefault(m.Currency, 0m);

                return new ProductDetailAiModelChartDto(
                    AiModelId: m.Id,
                    Name: m.Name,
                    Provider: m.Provider,
                    ModelName: m.ModelName,
                    Status: m.Status,
                    Currency: m.Currency,
                    InputPricePerMillion: m.InputPricePerMillion,
                    CachedInputPricePerMillion: m.CachedInputPricePerMillion,
                    OutputPricePerMillion: m.OutputPricePerMillion,
                    RequestCount: reqs,
                    ErrorCount: errs,
                    SuccessRatePercent: CalculateSuccessRate(reqs, errs),
                    InputTokens: inTok,
                    CachedInputTokens: cacheTok,
                    OutputTokens: outTok,
                    TotalTokens: totTok,
                    TokenSharePercent: CalculateSharePercent(totTok, totalTokens),
                    CacheHitRatePercent: CalculateCacheHitRate(inTok, cacheTok),
                    InputCost: inCost,
                    CachedInputCost: cacheCost,
                    OutputCost: outCost,
                    TotalCost: totCost,
                    CostSharePercent: CalculateSharePercent(totCost, currencyTotal),
                    EstimatedCacheSavings: ProductAiValidationRules.CalculateEstimatedCacheSavings(
                        cacheTok, m.InputPricePerMillion, m.CachedInputPricePerMillion),
                    AvgCostPer1kRequests: reqs > 0 ? Math.Round(totCost / reqs * 1000m, 6) : null);
            })
            .OrderByDescending(x => x.TotalCost)
            .ThenByDescending(x => x.TotalTokens)
            .ThenBy(x => x.AiModelId)
            .ToList();

        // Task Breakdown
        var taskBreakdown = taskRows
            .Select(t =>
            {
                var m = modelById[t.ProductAiModelId];
                var totTok = t.InputTokens + t.CachedInputTokens + t.OutputTokens;
                var currencyTotal = currencyTotalCostMap.GetValueOrDefault(t.Currency, 0m);

                return new ProductDetailAiTaskChartDto(
                    TaskName: t.TaskName,
                    AiModelId: m.Id,
                    AiModelName: m.Name,
                    Provider: m.Provider,
                    ModelName: m.ModelName,
                    Currency: t.Currency,
                    RequestCount: t.RequestCount,
                    ErrorCount: t.ErrorCount,
                    SuccessRatePercent: CalculateSuccessRate(t.RequestCount, t.ErrorCount),
                    InputTokens: t.InputTokens,
                    CachedInputTokens: t.CachedInputTokens,
                    OutputTokens: t.OutputTokens,
                    TotalTokens: totTok,
                    TokenSharePercent: CalculateSharePercent(totTok, totalTokens),
                    InputCost: t.InputCost,
                    CachedInputCost: t.CachedInputCost,
                    OutputCost: t.OutputCost,
                    TotalCost: t.TotalCost,
                    CostSharePercent: CalculateSharePercent(t.TotalCost, currencyTotal),
                    CostPer1kRequests: t.RequestCount > 0 ? Math.Round(t.TotalCost / t.RequestCount * 1000m, 6) : null);
            })
            .OrderByDescending(x => x.TotalCost)
            .ThenByDescending(x => x.TotalTokens)
            .ThenBy(x => x.TaskName)
            .ToList();

        // Usage Trend (daily when <= 45 days, monthly otherwise)
        var usageTrend = BuildDetailTrend(period, primaryCurrency, modelById, dailyRows);

        return new ProductDetailAiAnalyticsResponse(
            PeriodInfo: period,
            Kpis: kpis,
            TokenTierBreakdown: tokenTierBreakdown,
            ModelBreakdown: modelBreakdown,
            TaskBreakdown: taskBreakdown,
            UsageTrend: usageTrend);
    }

    private async Task<Dictionary<ulong, ProductAiUsageSummaryDto>> LoadSummariesByModelsAsync(
        List<ProductAiModel> models,
        DateOnly? fromDate,
        DateOnly? toDate,
        CancellationToken cancellationToken)
    {
        var db = GetDbContext();
        var modelIds = models.Select(m => m.Id).ToArray();
        var modelById = models.ToDictionary(m => m.Id);

        var usagesQuery = db.ProductAiUsages.AsNoTracking()
            .Where(u => modelIds.Contains(u.ProductAiModelId));

        if (fromDate.HasValue)
            usagesQuery = usagesQuery.Where(u => u.UsageDate >= fromDate.Value);

        if (toDate.HasValue)
            usagesQuery = usagesQuery.Where(u => u.UsageDate <= toDate.Value);

        var grouped = await usagesQuery
            .GroupBy(u => u.ProductAiModelId)
            .Select(g => new
            {
                ModelId = g.Key,
                TotalRequests = g.Sum(x => (long)x.RequestCount),
                TotalErrors = g.Sum(x => (long)x.ErrorCount),
                TotalInputTokens = g.Sum(x => x.InputTokens),
                TotalCachedInputTokens = g.Sum(x => x.CachedInputTokens),
                TotalOutputTokens = g.Sum(x => x.OutputTokens),
                TotalInputCost = g.Sum(x => x.InputCost),
                TotalCachedInputCost = g.Sum(x => x.CachedInputCost),
                TotalOutputCost = g.Sum(x => x.OutputCost),
                TotalCost = g.Sum(x => x.Cost),
                TaskCount = g.Select(x => x.TaskName).Distinct().Count()
            })
            .ToListAsync(cancellationToken);

        return grouped.ToDictionary(
            x => x.ModelId,
            x =>
            {
                var m = modelById[x.ModelId];
                return new ProductAiUsageSummaryDto(
                    x.TotalRequests,
                    x.TotalErrors,
                    x.TotalInputTokens,
                    x.TotalCachedInputTokens,
                    x.TotalOutputTokens,
                    x.TotalInputTokens + x.TotalCachedInputTokens + x.TotalOutputTokens,
                    x.TotalInputCost,
                    x.TotalCachedInputCost,
                    x.TotalOutputCost,
                    x.TotalCost,
                    ProductAiValidationRules.CalculateEstimatedCacheSavings(
                        x.TotalCachedInputTokens, m.InputPricePerMillion, m.CachedInputPricePerMillion),
                    x.TaskCount);
            });
    }

    private static List<ProductDetailAiTrendPointDto> BuildDetailTrend(
        ProductAnalyticsPeriodDto period,
        string primaryCurrency,
        Dictionary<ulong, ProductAiModel> modelById,
        List<DailyDetailUsageRow> dailyRows)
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

        var result = new List<ProductDetailAiTrendPointDto>(buckets.Count);
        foreach (var (label, start, end) in buckets)
        {
            var slice = dailyRows.Where(r => r.UsageDate >= start && r.UsageDate <= end).ToList();
            var primarySlice = slice.Where(r => r.Currency == primaryCurrency).ToList();

            var byModel = slice
                .GroupBy(r => (r.ProductAiModelId, r.Currency))
                .Select(g =>
                {
                    var m = modelById[g.Key.ProductAiModelId];
                    var inTok = g.Sum(x => x.InputTokens);
                    var cacheTok = g.Sum(x => x.CachedInputTokens);
                    var outTok = g.Sum(x => x.OutputTokens);

                    return new ProductDetailAiTrendModelSliceDto(
                        AiModelId: m.Id,
                        Name: m.Name,
                        Provider: m.Provider,
                        ModelName: m.ModelName,
                        Currency: g.Key.Currency,
                        RequestCount: g.Sum(x => x.RequestCount),
                        ErrorCount: g.Sum(x => x.ErrorCount),
                        InputTokens: inTok,
                        CachedInputTokens: cacheTok,
                        OutputTokens: outTok,
                        TotalTokens: inTok + cacheTok + outTok,
                        InputCost: g.Sum(x => x.InputCost),
                        CachedInputCost: g.Sum(x => x.CachedInputCost),
                        OutputCost: g.Sum(x => x.OutputCost),
                        TotalCost: g.Sum(x => x.TotalCost));
                })
                .OrderByDescending(x => x.TotalCost)
                .ThenBy(x => x.AiModelId)
                .ToList();

            var inTokens = slice.Sum(r => r.InputTokens);
            var cachedTokens = slice.Sum(r => r.CachedInputTokens);
            var outTokens = slice.Sum(r => r.OutputTokens);

            result.Add(new ProductDetailAiTrendPointDto(
                Label: label,
                FromDate: start,
                ToDate: end,
                RequestCount: slice.Sum(r => r.RequestCount),
                ErrorCount: slice.Sum(r => r.ErrorCount),
                InputTokens: inTokens,
                CachedInputTokens: cachedTokens,
                OutputTokens: outTokens,
                TotalTokens: inTokens + cachedTokens + outTokens,
                PrimaryCurrency: primaryCurrency,
                InputCost: primarySlice.Sum(r => r.InputCost),
                CachedInputCost: primarySlice.Sum(r => r.CachedInputCost),
                OutputCost: primarySlice.Sum(r => r.OutputCost),
                TotalCost: primarySlice.Sum(r => r.TotalCost),
                ByModel: byModel));
        }

        return result;
    }

    private static ProductAnalyticsPeriodDto ResolvePeriod(GetProductDetailAiAnalyticsQuery filter)
    {
        var now = DateTime.UtcNow.AddHours(7);
        var today = DateOnly.FromDateTime(now);

        var effectivePeriodType = filter.PeriodType ?? (
            filter.FromDate.HasValue || filter.ToDate.HasValue ? DashboardPeriodType.Custom :
            filter.SpecificDay.HasValue ? DashboardPeriodType.Day :
            filter.Month.HasValue ? DashboardPeriodType.Month :
            filter.Quarter.HasValue ? DashboardPeriodType.Quarter :
            filter.Year.HasValue ? DashboardPeriodType.Year :
            DashboardPeriodType.Quarter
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

    private static decimal CalculateGrowthPercent(decimal current, decimal compare) =>
        compare > 0m ? Math.Round((current - compare) / compare * 100m, 1) : 0m;

    private static decimal CalculateSharePercent(decimal part, decimal total) =>
        total > 0m ? Math.Round(part / total * 100m, 1) : 0m;

    private static decimal CalculateCacheHitRate(long inputTokens, long cachedInputTokens)
    {
        var totalPromptTokens = inputTokens + cachedInputTokens;
        return totalPromptTokens > 0
            ? Math.Round((decimal)cachedInputTokens / totalPromptTokens * 100m, 1)
            : 0m;
    }

    private static decimal? CalculateSuccessRate(long requests, long errors) =>
        requests > 0 ? Math.Round(Math.Max(0m, (decimal)(requests - errors) / requests * 100m), 1) : null;

    private sealed record DailyDetailUsageRow(
        ulong ProductAiModelId,
        DateOnly UsageDate,
        string Currency,
        long RequestCount,
        long ErrorCount,
        long InputTokens,
        long CachedInputTokens,
        long OutputTokens,
        decimal InputCost,
        decimal CachedInputCost,
        decimal OutputCost,
        decimal TotalCost);

    private sealed record CompareDetailUsageRow(
        ulong ProductAiModelId,
        string Currency,
        long RequestCount,
        long TotalTokens,
        decimal TotalCost);

    private sealed record TaskDetailUsageRow(
        ulong ProductAiModelId,
        string TaskName,
        string Currency,
        long RequestCount,
        long ErrorCount,
        long InputTokens,
        long CachedInputTokens,
        long OutputTokens,
        decimal InputCost,
        decimal CachedInputCost,
        decimal OutputCost,
        decimal TotalCost);
}
