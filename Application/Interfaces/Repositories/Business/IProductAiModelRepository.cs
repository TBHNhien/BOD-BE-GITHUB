using Application.Handlers.Products.DTOs;
using Domain.Entities.Business;

namespace Application.Interfaces.Repositories.Business;

public interface IProductAiModelRepository : IBaseRepository<ProductAiModel>
{
    Task<List<ProductAiModelResponse>> GetByProductWithSummaryAsync(
        ulong productId,
        string? status,
        DateOnly? fromDate,
        DateOnly? toDate,
        CancellationToken cancellationToken = default);

    Task<ProductAiModelResponse?> GetDetailsWithSummaryAsync(
        ulong productId,
        ulong aiModelId,
        DateOnly? fromDate,
        DateOnly? toDate,
        CancellationToken cancellationToken = default);
}
