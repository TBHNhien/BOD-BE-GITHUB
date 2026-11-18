using Domain.Entities.Business;

namespace Application.Interfaces.Repositories.Business;

public interface IProductRepository : IBaseRepository<Product>
{
    Task<bool> CodeExistsAsync(string code, ulong? excludingId = null, CancellationToken cancellationToken = default);
}
