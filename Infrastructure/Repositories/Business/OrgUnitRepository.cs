using Application.Interfaces.Repositories.Business;
using Domain.Entities.Business;
using Infrastructure.EntityFrameworkCore;

namespace Infrastructure.Repositories.Business;

public class OrgUnitRepository(IDbContextResolver dbContextResolver)
    : BaseRepository<OrgUnit>(dbContextResolver), IOrgUnitRepository
{
    public async Task<bool> CodeExistsAsync(string code, CancellationToken cancellationToken = default)
    {
        using var scope = GetDbContext().DisableSoftDelete();
        return await AnyAsync(x => x.Code == code, cancellationToken);
    }

    public async Task<bool> AnyIncludingDeletedAsync(CancellationToken cancellationToken = default)
    {
        using var scope = GetDbContext().DisableSoftDelete();
        return await AnyAsync(cancellationToken: cancellationToken);
    }
}
