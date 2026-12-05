using Application.Handlers.Products.DTOs;
using Application.Interfaces.Paginate;
using Domain.Entities.Business;

namespace Application.Interfaces.Repositories.Business;

public interface IProductAiUsageRepository : IBaseRepository<ProductAiUsage>
{
    Task<IPaginate<ProductAiUsageResponse>> GetPagedByProductAsync(
        ulong productId,
        ulong? aiModelId,
        string? search,
        DateOnly? fromDate,
        DateOnly? toDate,
        int page,
        int pageSize,
        CancellationToken cancellationToken = default);
}
