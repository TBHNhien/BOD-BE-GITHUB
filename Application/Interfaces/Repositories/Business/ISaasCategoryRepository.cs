using System.Linq.Expressions;
using Application.Handlers.SaasCategories.DTOs;
using Domain.Entities.Business;

namespace Application.Interfaces.Repositories.Business;

public interface ISaasCategoryRepository : IBaseRepository<SaasCategory>
{
    Task<bool> CodeExistsAsync(string code, CancellationToken cancellationToken = default);
    Task<SaasCategory?> GetForUpdateAsync(ulong id, CancellationToken cancellationToken);
    Task<SaasCategory?> GetByIdIncludingDeletedAsync(ulong id, CancellationToken cancellationToken);
    Task<SaasCategory?> GetActiveByIdAsync(ulong id, CancellationToken cancellationToken);
    Task<bool> HasSubscriptionsAsync(ulong id, CancellationToken cancellationToken);
    Task<List<SaasCategoryResponse>> GetListForReportingAsync(
        Expression<Func<SaasCategory, bool>> predicate, CancellationToken cancellationToken);
    Task<SaasCategoryResponse?> GetDetailsForReportingAsync(ulong id, CancellationToken cancellationToken);
}
