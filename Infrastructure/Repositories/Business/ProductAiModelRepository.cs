using Application.Handlers.Products.DTOs;
using Application.Interfaces.Repositories.Business;
using Domain.Entities.Business;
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

        var modelIds = models.Select(m => m.Id).ToArray();
        var summaries = await LoadSummariesByModelIdsAsync(modelIds, fromDate, toDate, cancellationToken);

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

        var summaries = await LoadSummariesByModelIdsAsync([model.Id], fromDate, toDate, cancellationToken);
        return ProductAiModelResponse.FromEntity(
            model,
            summaries.GetValueOrDefault(model.Id, ProductAiUsageSummaryDto.Empty));
    }

    private async Task<Dictionary<ulong, ProductAiUsageSummaryDto>> LoadSummariesByModelIdsAsync(
        ulong[] modelIds,
        DateOnly? fromDate,
        DateOnly? toDate,
        CancellationToken cancellationToken)
    {
        var db = GetDbContext();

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
                TotalCost = g.Sum(x => x.Cost),
                TaskCount = g.Select(x => x.TaskName).Distinct().Count()
            })
            .ToListAsync(cancellationToken);

        return grouped.ToDictionary(
            x => x.ModelId,
            x => new ProductAiUsageSummaryDto(
                x.TotalRequests,
                x.TotalErrors,
                x.TotalInputTokens,
                x.TotalCachedInputTokens,
                x.TotalOutputTokens,
                x.TotalInputTokens + x.TotalCachedInputTokens + x.TotalOutputTokens,
                x.TotalCost,
                x.TaskCount));
    }
}
