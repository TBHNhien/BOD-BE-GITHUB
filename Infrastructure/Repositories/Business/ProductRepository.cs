using Application.Interfaces.Repositories.Business;
using Domain.Entities.Business;
using Infrastructure.EntityFrameworkCore;

namespace Infrastructure.Repositories.Business;

public class ProductRepository(IDbContextResolver dbContextResolver)
    : BaseRepository<Product>(dbContextResolver), IProductRepository
{
    public async Task<bool> CodeExistsAsync(
        string code, ulong? excludingId = null, CancellationToken cancellationToken = default)
    {
        // The unique index also reserves codes belonging to soft-deleted products.
        using var scope = GetDbContext().DisableSoftDelete();
        return await AnyAsync(
            x => x.Code == code && (!excludingId.HasValue || x.Id != excludingId.Value),
            cancellationToken);
    }
}
