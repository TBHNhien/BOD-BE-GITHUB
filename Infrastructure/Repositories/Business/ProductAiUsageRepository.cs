using Application.Common.Extensions;
using Application.Common.Helpers;
using Application.Handlers.Products.DTOs;
using Application.Interfaces.Paginate;
using Application.Interfaces.Repositories.Business;
using Domain.Entities.Business;
using Infrastructure.EntityFrameworkCore;

namespace Infrastructure.Repositories.Business;

public class ProductAiUsageRepository(IDbContextResolver dbContextResolver)
    : BaseRepository<ProductAiUsage>(dbContextResolver), IProductAiUsageRepository
{
    public Task<IPaginate<ProductAiUsageResponse>> GetPagedByProductAsync(
        ulong productId,
        ulong? aiModelId,
        string? search,
        DateOnly? fromDate,
        DateOnly? toDate,
        int page,
        int pageSize,
        CancellationToken cancellationToken = default)
    {
        var searchPredicate = SearchNormalizer.BuildVietnameseTextSearchPredicate<ProductAiUsage>(
            search,
            x => x.TaskName,
            x => x.ProductAiModel.Name,
            x => x.ProductAiModel.ModelName,
            x => x.Notes);

        var filterPredicate = searchPredicate.AndAlso(x =>
            x.ProductAiModel.ProductId == productId &&
            x.ProductAiModel.DeletedAt == null &&
            (!aiModelId.HasValue || x.ProductAiModelId == aiModelId.Value) &&
            (!fromDate.HasValue || x.UsageDate >= fromDate.Value) &&
            (!toDate.HasValue || x.UsageDate <= toDate.Value));

        return GetPagingListAsync(
            selector: x => new ProductAiUsageResponse
            {
                Id = x.Id,
                ProductId = x.ProductAiModel.ProductId,
                ProductAiModelId = x.ProductAiModelId,
                AiModelDisplayName = x.ProductAiModel.Name,
                Provider = x.ProductAiModel.Provider,
                ModelName = x.ProductAiModel.ModelName,
                UsageDate = x.UsageDate,
                TaskName = x.TaskName,
                RequestCount = x.RequestCount,
                ErrorCount = x.ErrorCount,
                InputTokens = x.InputTokens,
                CachedInputTokens = x.CachedInputTokens,
                OutputTokens = x.OutputTokens,
                InputCost = x.InputCost,
                CachedInputCost = x.CachedInputCost,
                OutputCost = x.OutputCost,
                Cost = x.Cost,
                Currency = x.Currency,
                Notes = x.Notes,
                CreatorId = x.CreatorId,
                CreatedAt = x.CreatedAt,
                LastModifierId = x.LastModifierId,
                LastModifiedAt = x.LastModifiedAt
            },
            predicate: filterPredicate,
            orderBy: q => q.OrderByDescending(x => x.UsageDate).ThenByDescending(x => x.Id),
            page: page,
            size: pageSize,
            cancellationToken: cancellationToken);
    }
}
