using Application.Interfaces.Repositories.Business;
using Domain.Entities.Business;
using Infrastructure.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;

namespace Infrastructure.Repositories.Business;

public class PartnerRepository(IDbContextResolver dbContextResolver)
    : BaseRepository<Partner>(dbContextResolver), IPartnerRepository
{
    public async Task<bool> CodeExistsAsync(
        string code, ulong? excludingId = null, CancellationToken cancellationToken = default)
    {
        using var scope = GetDbContext().DisableSoftDelete();
        return await AnyAsync(
            partner => partner.Code == code && (!excludingId.HasValue || partner.Id != excludingId.Value),
            cancellationToken);
    }

    public Task<Partner?> GetForUpdateAsync(ulong id, CancellationToken cancellationToken) =>
        GetDbContext().Partners
            // Serialize updates and deletes, including against the lock used by Project–Partner sync.
            .FromSql($"SELECT * FROM partners WHERE id = {checked((long)id)} AND deleted_at IS NULL FOR UPDATE")
            .FirstOrDefaultAsync(cancellationToken);
}
