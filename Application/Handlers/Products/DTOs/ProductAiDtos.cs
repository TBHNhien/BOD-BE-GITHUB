using System.Text.Json;
using System.Text.RegularExpressions;
using Domain.Entities.Business;

namespace Application.Handlers.Products.DTOs;

public record ResolvedUsageCosts(
    decimal InputCost,
    decimal CachedInputCost,
    decimal OutputCost,
    decimal TotalCost);

public static partial class ProductAiValidationRules
{
    public static readonly HashSet<string> AllowedStatuses = new(StringComparer.Ordinal)
    {
        "ACTIVE",
        "INACTIVE",
        "DEPRECATED"
    };

    [GeneratedRegex("^[A-Z]{3}$")]
    public static partial Regex CurrencyCodeRegex();

    public static ResolvedUsageCosts ResolveUsageCosts(
        decimal? requestedCost,
        long inputTokens,
        long cachedInputTokens,
        long outputTokens,
        ProductAiModel aiModel)
    {
        var rawIn = Math.Round(
            inputTokens * (aiModel.InputPricePerMillion ?? 0m) / 1_000_000m,
            6,
            MidpointRounding.AwayFromZero);
        var rawCached = Math.Round(
            cachedInputTokens * (aiModel.CachedInputPricePerMillion ?? 0m) / 1_000_000m,
            6,
            MidpointRounding.AwayFromZero);
        var rawOut = Math.Round(
            outputTokens * (aiModel.OutputPricePerMillion ?? 0m) / 1_000_000m,
            6,
            MidpointRounding.AwayFromZero);
        var rawTotal = rawIn + rawCached + rawOut;

        if (!requestedCost.HasValue)
            return new ResolvedUsageCosts(rawIn, rawCached, rawOut, rawTotal);

        var total = Math.Round(requestedCost.Value, 6, MidpointRounding.AwayFromZero);
        if (total <= 0m)
            return new ResolvedUsageCosts(0m, 0m, 0m, 0m);

        // Allocate manual cost proportionally by unit-price weights when available, else by token weights.
        if (rawTotal > 0m)
        {
            var inCost = Math.Round(total * (rawIn / rawTotal), 6, MidpointRounding.AwayFromZero);
            var cachedCost = Math.Round(total * (rawCached / rawTotal), 6, MidpointRounding.AwayFromZero);
            return FinalizeThreeWayAllocation(total, inCost, cachedCost);
        }

        var totalTokens = inputTokens + cachedInputTokens + outputTokens;
        if (totalTokens > 0)
        {
            var inCost = Math.Round(total * ((decimal)inputTokens / totalTokens), 6, MidpointRounding.AwayFromZero);
            var cachedCost = Math.Round(total * ((decimal)cachedInputTokens / totalTokens), 6, MidpointRounding.AwayFromZero);
            return FinalizeThreeWayAllocation(total, inCost, cachedCost);
        }

        return new ResolvedUsageCosts(total, 0m, 0m, total);
    }

    public static decimal CalculateEstimatedCacheSavings(
        long cachedInputTokens,
        decimal? inputPricePerMillion,
        decimal? cachedInputPricePerMillion)
    {
        if (cachedInputTokens <= 0 || !inputPricePerMillion.HasValue)
            return 0m;

        var diffPerMillion = inputPricePerMillion.Value - (cachedInputPricePerMillion ?? 0m);
        return diffPerMillion > 0m
            ? Math.Round(cachedInputTokens * diffPerMillion / 1_000_000m, 6, MidpointRounding.AwayFromZero)
            : 0m;
    }

    private static ResolvedUsageCosts FinalizeThreeWayAllocation(
        decimal total,
        decimal inCost,
        decimal cachedCost)
    {
        if (inCost > total)
            inCost = total;
        if (inCost + cachedCost > total)
            cachedCost = total - inCost;
        var outCost = total - inCost - cachedCost;
        return new ResolvedUsageCosts(inCost, cachedCost, outCost, total);
    }
}

public record ProductAiUsageSummaryDto(
    long TotalRequests,
    long TotalErrors,
    long TotalInputTokens,
    long TotalCachedInputTokens,
    long TotalOutputTokens,
    long TotalTokens,
    decimal TotalInputCost,
    decimal TotalCachedInputCost,
    decimal TotalOutputCost,
    decimal TotalCost,
    decimal EstimatedCacheSavings,
    int TaskCount)
{
    public static readonly ProductAiUsageSummaryDto Empty = new(0, 0, 0, 0, 0, 0, 0m, 0m, 0m, 0m, 0m, 0);
}

public class ProductAiModelResponse
{
    public ulong Id { get; set; }
    public ulong ProductId { get; set; }
    public string Name { get; set; } = string.Empty;
    public string Provider { get; set; } = string.Empty;
    public string ModelName { get; set; } = string.Empty;
    public string? ExternalKey { get; set; }
    public string Status { get; set; } = string.Empty;
    public string? Description { get; set; }
    public decimal? InputPricePerMillion { get; set; }
    public decimal? CachedInputPricePerMillion { get; set; }
    public decimal? OutputPricePerMillion { get; set; }
    public string Currency { get; set; } = "USD";
    public JsonElement? ExtraSettings { get; set; }
    public ulong? CreatorId { get; set; }
    public DateTime? CreatedAt { get; set; }
    public ulong? LastModifierId { get; set; }
    public DateTime? LastModifiedAt { get; set; }
    public ProductAiUsageSummaryDto UsageSummary { get; set; } = ProductAiUsageSummaryDto.Empty;

    public static ProductAiModelResponse FromEntity(ProductAiModel entity, ProductAiUsageSummaryDto? summary = null) =>
        new()
        {
            Id = entity.Id,
            ProductId = entity.ProductId,
            Name = entity.Name,
            Provider = entity.Provider,
            ModelName = entity.ModelName,
            ExternalKey = entity.ExternalKey,
            Status = entity.Status,
            Description = entity.Description,
            InputPricePerMillion = entity.InputPricePerMillion,
            CachedInputPricePerMillion = entity.CachedInputPricePerMillion,
            OutputPricePerMillion = entity.OutputPricePerMillion,
            Currency = entity.Currency,
            ExtraSettings = entity.ExtraSettings,
            CreatorId = entity.CreatorId,
            CreatedAt = entity.CreatedAt,
            LastModifierId = entity.LastModifierId,
            LastModifiedAt = entity.LastModifiedAt,
            UsageSummary = summary ?? ProductAiUsageSummaryDto.Empty
        };
}

public class ProductAiUsageResponse
{
    public ulong Id { get; set; }
    public ulong ProductId { get; set; }
    public ulong ProductAiModelId { get; set; }
    public string AiModelDisplayName { get; set; } = string.Empty;
    public string Provider { get; set; } = string.Empty;
    public string ModelName { get; set; } = string.Empty;
    public DateOnly UsageDate { get; set; }
    public string TaskName { get; set; } = string.Empty;
    public int RequestCount { get; set; }
    public int ErrorCount { get; set; }
    public long InputTokens { get; set; }
    public long CachedInputTokens { get; set; }
    public long OutputTokens { get; set; }
    public long TotalTokens => InputTokens + CachedInputTokens + OutputTokens;
    public decimal InputCost { get; set; }
    public decimal CachedInputCost { get; set; }
    public decimal OutputCost { get; set; }
    public decimal Cost { get; set; }
    public string Currency { get; set; } = "USD";
    public string? Notes { get; set; }
    public ulong? CreatorId { get; set; }
    public DateTime? CreatedAt { get; set; }
    public ulong? LastModifierId { get; set; }
    public DateTime? LastModifiedAt { get; set; }

    public static ProductAiUsageResponse FromEntities(ProductAiUsage usage, ProductAiModel aiModel) =>
        new()
        {
            Id = usage.Id,
            ProductId = aiModel.ProductId,
            ProductAiModelId = usage.ProductAiModelId,
            AiModelDisplayName = aiModel.Name,
            Provider = aiModel.Provider,
            ModelName = aiModel.ModelName,
            UsageDate = usage.UsageDate,
            TaskName = usage.TaskName,
            RequestCount = usage.RequestCount,
            ErrorCount = usage.ErrorCount,
            InputTokens = usage.InputTokens,
            CachedInputTokens = usage.CachedInputTokens,
            OutputTokens = usage.OutputTokens,
            InputCost = usage.InputCost,
            CachedInputCost = usage.CachedInputCost,
            OutputCost = usage.OutputCost,
            Cost = usage.Cost,
            Currency = usage.Currency,
            Notes = usage.Notes,
            CreatorId = usage.CreatorId,
            CreatedAt = usage.CreatedAt,
            LastModifierId = usage.LastModifierId,
            LastModifiedAt = usage.LastModifiedAt
        };
}
