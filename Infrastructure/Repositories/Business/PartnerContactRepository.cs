using Application.Interfaces.Repositories.Business;
using Domain.Entities.Business;
using Infrastructure.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;

namespace Infrastructure.Repositories.Business;

public class PartnerContactRepository(IDbContextResolver dbContextResolver)
    : BaseRepository<PartnerContact>(dbContextResolver), IPartnerContactRepository
{
    public Task<List<PartnerContact>> GetByPartnerIdAsync(ulong partnerId, CancellationToken cancellationToken = default) =>
        GetDbContext().PartnerContacts
            .AsNoTracking()
            .Where(x => x.PartnerId == partnerId)
            .OrderBy(x => x.Name)
            .ThenBy(x => x.Id)
            .ToListAsync(cancellationToken);
}
